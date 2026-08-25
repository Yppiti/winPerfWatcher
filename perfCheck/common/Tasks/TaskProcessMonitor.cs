using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace perfCheck.Common.Tasks
{
    internal sealed class TaskProcessMonitor
    {
        private const uint ProcessQueryLimitedInformation = 0x1000;

        // Some essential processes are not consistently flagged as critical by Windows.
        private static readonly HashSet<string> ProtectedProcessNames = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
        {
            "System", "Idle", "Registry", "smss", "csrss", "wininit", "services", "lsass",
            "winlogon", "svchost", "fontdrvhost", "dwm", "sihost", "taskhostw", "RuntimeBroker",
            "SecurityHealthService", "SecurityHealthSystray", "MsMpEng", "NisSrv", "SgrmBroker",
            "WmiPrvSE", "SearchIndexer", "spoolsv", "LsaIso", "Memory Compression"
        };

        private readonly Dictionary<string, TimeSpan> previousProcessorTimes = new Dictionary<string, TimeSpan>();
        private readonly Dictionary<string, string> executablePaths = new Dictionary<string, string>();
        private readonly int currentProcessId;
        private DateTime previousSampleUtc;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsProcessCritical(IntPtr process, [MarshalAs(UnmanagedType.Bool)] out bool critical);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(IntPtr process, int flags,
            StringBuilder executablePath, ref int size);

        internal TaskProcessMonitor()
        {
            using (Process current = Process.GetCurrentProcess()) currentProcessId = current.Id;
        }

        internal List<RunningTaskInfo> Capture()
        {
            DateTime now = DateTime.UtcNow;
            double elapsedMilliseconds = previousSampleUtc == default(DateTime)
                ? 0d : Math.Max((now - previousSampleUtc).TotalMilliseconds, 1d);
            Dictionary<string, TimeSpan> currentProcessorTimes = new Dictionary<string, TimeSpan>();
            List<RunningTaskInfo> tasks = new List<RunningTaskInfo>();

            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    RunningTaskInfo task = ReadProcess(process, elapsedMilliseconds, currentProcessorTimes);
                    if (task != null) tasks.Add(task);
                }
                catch (InvalidOperationException) { }
                catch (Win32Exception) { }
                catch (UnauthorizedAccessException) { }
                finally
                {
                    process.Dispose();
                }
            }

            previousProcessorTimes.Clear();
            foreach (KeyValuePair<string, TimeSpan> sample in currentProcessorTimes)
                previousProcessorTimes[sample.Key] = sample.Value;

            foreach (string sampleKey in executablePaths.Keys.ToArray())
                if (!currentProcessorTimes.ContainsKey(sampleKey)) executablePaths.Remove(sampleKey);
            previousSampleUtc = now;

            return tasks.OrderByDescending(task => task.CpuUsage)
                .ThenByDescending(task => task.MemoryBytes)
                .ThenBy(task => task.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        internal bool TryTerminate(RunningTaskInfo task, out string message)
        {
            if (task == null)
            {
                message = "Select a running task first.";
                return false;
            }

            if (task.IsProtected)
            {
                message = "This process is protected and cannot be ended.";
                return false;
            }

            try
            {
                using (Process process = Process.GetProcessById(task.ProcessId))
                {
                    // PIDs can be reused between refreshes; do not kill a different process by mistake.
                    if (!string.Equals(process.ProcessName, task.Name, StringComparison.OrdinalIgnoreCase) ||
                        process.StartTime.ToUniversalTime() != task.StartTimeUtc)
                    {
                        message = "The selected process has changed. Refresh the task list and try again.";
                        return false;
                    }

                    // Recheck the live process rather than trusting a potentially stale grid row.
                    string protectionReason = GetProtectionReason(process);
                    if (!string.IsNullOrEmpty(protectionReason))
                    {
                        message = "This process is protected: " + protectionReason;
                        return false;
                    }

                    process.Kill();
                    message = task.Name + " was ended successfully.";
                    return true;
                }
            }
            catch (ArgumentException)
            {
                message = "The selected task is no longer running.";
                return false;
            }
            catch (InvalidOperationException)
            {
                message = "The selected task has already exited.";
                return false;
            }
            catch (Win32Exception exception)
            {
                message = "Windows did not allow this task to be ended: " + exception.Message;
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                message = "You do not have permission to end this task.";
                return false;
            }
        }

        private RunningTaskInfo ReadProcess(Process process, double elapsedMilliseconds,
            IDictionary<string, TimeSpan> currentProcessorTimes)
        {
            int processId = process.Id;
            string name = process.ProcessName;
            DateTime startTime = default(DateTime);
            long memory = 0;
            int threads = 0;
            string windowTitle = string.Empty;
            TimeSpan processorTime = TimeSpan.Zero;
            bool canInspect = true;

            try
            {
                startTime = process.StartTime.ToUniversalTime();
                processorTime = process.TotalProcessorTime;
                memory = process.WorkingSet64;
                threads = process.Threads.Count;
                windowTitle = process.MainWindowTitle;
            }
            catch (Win32Exception) { canInspect = false; }
            catch (UnauthorizedAccessException) { canInspect = false; }

            // Start time keeps samples separate when Windows recycles a PID.
            string sampleKey = processId + ":" + startTime.Ticks;
            string executablePath = string.Empty;
            float cpuUsage = 0f;
            if (canInspect)
            {
                TimeSpan previous;
                if (elapsedMilliseconds > 0 && previousProcessorTimes.TryGetValue(sampleKey, out previous))
                {
                    double processorMilliseconds = Math.Max(0d, (processorTime - previous).TotalMilliseconds);
                    // Match Task Manager's system-wide percentage instead of reporting per-core usage.
                    cpuUsage = (float)Math.Min(100d,
                        processorMilliseconds / elapsedMilliseconds / Environment.ProcessorCount * 100d);
                }
                currentProcessorTimes[sampleKey] = processorTime;

                if (!executablePaths.TryGetValue(sampleKey, out executablePath))
                {
                    executablePath = GetExecutablePath(process);
                    // Process modules are expensive to query, and an executable cannot change after launch.
                    executablePaths[sampleKey] = executablePath;
                }
            }

            // If we cannot inspect it, we also cannot safely offer an End Task action.
            string protectionReason = canInspect ? GetProtectionReason(process) : "Access restricted";
            return new RunningTaskInfo
            {
                ProcessId = processId,
                Name = name,
                ExecutablePath = executablePath,
                WindowTitle = windowTitle,
                CpuUsage = cpuUsage,
                MemoryBytes = memory,
                ThreadCount = threads,
                StartTimeUtc = startTime,
                IsProtected = !string.IsNullOrEmpty(protectionReason),
                ProtectionReason = protectionReason
            };
        }

        private static string GetExecutablePath(Process process)
        {
            IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, process.Id);
            if (handle != IntPtr.Zero)
            {
                try
                {
                    // MainModule cannot inspect a 64-bit process from this 32-bit application.
                    StringBuilder path = new StringBuilder(1024);
                    int length = path.Capacity;
                    if (QueryFullProcessImageName(handle, 0, path, ref length)) return path.ToString();
                }
                catch (EntryPointNotFoundException) { }
                finally
                {
                    CloseHandle(handle);
                }
            }

            try
            {
                ProcessModule module = process.MainModule;
                return module == null ? string.Empty : module.FileName;
            }
            catch (Win32Exception) { return string.Empty; }
            catch (UnauthorizedAccessException) { return string.Empty; }
            catch (InvalidOperationException) { return string.Empty; }
        }

        private string GetProtectionReason(Process process)
        {
            if (process.Id == currentProcessId) return "Performance Watcher cannot terminate itself";
            if (process.Id <= 4) return "Windows system process";
            if (ProtectedProcessNames.Contains(process.ProcessName)) return "Essential Windows process";

            try
            {
                // Session zero is reserved for services and other non-interactive system processes.
                if (process.SessionId == 0) return "Windows service or session-zero process";
            }
            catch (Win32Exception) { return "Access restricted"; }
            catch (UnauthorizedAccessException) { return "Access restricted"; }

            IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, process.Id);
            if (handle == IntPtr.Zero) return "Access restricted";

            try
            {
                bool critical;
                if (!IsProcessCritical(handle, out critical)) return "Process protection could not be verified";
                return critical ? "Critical Windows process" : string.Empty;
            }
            catch (EntryPointNotFoundException)
            {
                return string.Empty;
            }
            finally
            {
                CloseHandle(handle);
            }
        }
    }
}
