using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;
using perfCheck.Common.Compute;

namespace perfCheck.Common.Monitoring
{
    internal sealed class SystemPerformanceMonitor : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private sealed class MemoryStatus
        {
            // GlobalMemoryStatusEx expects the caller to set the structure size.
            internal uint Length = (uint)Marshal.SizeOf(typeof(MemoryStatus));
            internal uint MemoryLoad;
            internal ulong TotalPhysical;
            internal ulong AvailablePhysical;
            internal ulong TotalPageFile;
            internal ulong AvailablePageFile;
            internal ulong TotalVirtual;
            internal ulong AvailableVirtual;
            internal ulong AvailableExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatus status);

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        private readonly PerformanceCounter totalCpuCounter;
        private readonly PerformanceCounter[] coreCounters;
        private readonly PerformanceCounter diskUsageCounter;
        private readonly PerformanceCounter diskBytesCounter;
        private readonly PerformanceCounter processorPerformanceCounter;
        private readonly string processorName;
        private readonly int baseClockMhz;
        private long previousReceived;
        private long previousSent;
        private DateTime previousNetworkSampleUtc;
        private string previousNetworkAdapterId;

        internal SystemPerformanceMonitor()
        {
            totalCpuCounter = CreateCounter("Processor", "% Processor Time", "_Total");
            coreCounters = Enumerable.Range(0, Environment.ProcessorCount).Select(index =>
                CreateCounter("Processor", "% Processor Time", index.ToString(CultureInfo.InvariantCulture))).ToArray();
            diskUsageCounter = CreateCounter("PhysicalDisk", "% Disk Time", "_Total");
            diskBytesCounter = CreateCounter("PhysicalDisk", "Disk Bytes/sec", "_Total");
            processorPerformanceCounter = CreateCounter("Processor Information", "% Processor Performance", "_Total");

            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
            {
                processorName = key == null ? "Processor" : Convert.ToString(key.GetValue("ProcessorNameString", "Processor")).Trim();
                baseClockMhz = key == null ? 0 : Convert.ToInt32(key.GetValue("~MHz", 0));
            }

            // Rate counters need a baseline before their next sample has a useful value.
            ReadCounter(totalCpuCounter);
            foreach (PerformanceCounter counter in coreCounters) ReadCounter(counter);
            ReadCounter(diskUsageCounter);
            ReadCounter(diskBytesCounter);
            ReadCounter(processorPerformanceCounter);
        }

        internal PerformanceSnapshot Capture()
        {
            MemoryStatus memory = new MemoryStatus();
            GlobalMemoryStatusEx(memory);
            PerformanceSnapshot snapshot = new PerformanceSnapshot
            {
                CpuUsage = ClampPercent(ReadCounter(totalCpuCounter)),
                CoreUsage = coreCounters.Select(counter => ClampPercent(ReadCounter(counter))).ToArray(),
                TotalMemoryBytes = memory.TotalPhysical,
                AvailableMemoryBytes = memory.AvailablePhysical,
                DiskUsage = ClampPercent(ReadCounter(diskUsageCounter)),
                DiskBytesPerSecond = Math.Max(0f, ReadCounter(diskBytesCounter)),
                ProcessorPerformance = Math.Max(0f, ReadCounter(processorPerformanceCounter)),
                ProcessorName = processorName,
                BaseClockMhz = baseClockMhz,
                Uptime = TimeSpan.FromMilliseconds(GetTickCount64())
            };
            ReadNetwork(snapshot);
            ReadSystemDrive(snapshot);
            return snapshot;
        }

        internal Task<HardwareDetails> GetHardwareDetailsAsync()
        {
            return Task.Run(() =>
            {
                HardwareDetails details = new HardwareDetails
                {
                    ProcessorName = processorName,
                    LogicalProcessors = Environment.ProcessorCount,
                    MaxClockMhz = baseClockMhz
                };

                // WMI is only used for inventory; live monitoring still works if it is unavailable.
                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                        "SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed FROM Win32_Processor"))
                    using (ManagementObjectCollection results = searcher.Get())
                    {
                        foreach (ManagementObject processor in results)
                        {
                            details.ProcessorName = Convert.ToString(processor["Name"]).Trim();
                            details.PhysicalCores += ToInt(processor["NumberOfCores"]);
                            details.LogicalProcessors = Math.Max(details.LogicalProcessors,
                                ToInt(processor["NumberOfLogicalProcessors"]));
                            details.MaxClockMhz = Math.Max(details.MaxClockMhz, ToInt(processor["MaxClockSpeed"]));
                        }
                    }
                }
                catch (ManagementException) { }
                catch (UnauthorizedAccessException) { }

                // ConfiguredClockSpeed is preferable to the DIMM's advertised maximum.
                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                        "SELECT BankLabel, DeviceLocator, Capacity, ConfiguredClockSpeed, Speed, Manufacturer FROM Win32_PhysicalMemory"))
                    using (ManagementObjectCollection results = searcher.Get())
                    {
                        foreach (ManagementObject module in results)
                        {
                            ulong capacity;
                            ulong.TryParse(Convert.ToString(module["Capacity"]), out capacity);
                            int speed = ToInt(module["ConfiguredClockSpeed"]);
                            if (speed == 0) speed = ToInt(module["Speed"]);
                            string bank = Convert.ToString(module["DeviceLocator"]);
                            if (string.IsNullOrWhiteSpace(bank)) bank = Convert.ToString(module["BankLabel"]);
                            details.MemoryModules.Add(new MemoryModuleInfo
                            {
                                Bank = string.IsNullOrWhiteSpace(bank) ? "Memory slot" : bank.Trim(),
                                Capacity = UnitFormatter.FormatBytes(capacity),
                                Speed = speed > 0 ? speed.ToString(CultureInfo.InvariantCulture) + " MT/s" : "Not reported",
                                Manufacturer = Convert.ToString(module["Manufacturer"]).Trim()
                            });
                        }
                    }
                }
                catch (ManagementException) { }
                catch (UnauthorizedAccessException) { }

                return details;
            });
        }


        public void Dispose()
        {
            DisposeCounter(totalCpuCounter);
            DisposeCounter(diskUsageCounter);
            DisposeCounter(diskBytesCounter);
            DisposeCounter(processorPerformanceCounter);
            foreach (PerformanceCounter counter in coreCounters) DisposeCounter(counter);
        }

        private void ReadNetwork(PerformanceSnapshot snapshot)
        {
            try
            {
                // Prefer an adapter with a gateway so virtual adapters do not take over the display.
                NetworkInterface adapter = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(item => item.OperationalStatus == OperationalStatus.Up &&
                        item.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        item.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    .OrderByDescending(item => item.GetIPProperties().GatewayAddresses.Count > 0)
                    .ThenByDescending(item => item.Speed).FirstOrDefault();

                if (adapter == null) { snapshot.NetworkName = "No active network adapter"; return; }

                IPv4InterfaceStatistics statistics = adapter.GetIPv4Statistics();
                DateTime now = DateTime.UtcNow;
                snapshot.NetworkName = adapter.Name;
                snapshot.NetworkLinkSpeed = adapter.Speed;
                // Counters belong to an adapter, so discard the previous baseline after a switch.
                if (adapter.Id == previousNetworkAdapterId && previousNetworkSampleUtc != default(DateTime))
                {
                    double elapsed = Math.Max((now - previousNetworkSampleUtc).TotalSeconds, 0.1d);
                    snapshot.DownloadBytesPerSecond = (long)Math.Max(0d, (statistics.BytesReceived - previousReceived) / elapsed);
                    snapshot.UploadBytesPerSecond = (long)Math.Max(0d, (statistics.BytesSent - previousSent) / elapsed);
                }
                previousNetworkAdapterId = adapter.Id;
                previousReceived = statistics.BytesReceived;
                previousSent = statistics.BytesSent;
                previousNetworkSampleUtc = now;
            }
            catch (NetworkInformationException) { snapshot.NetworkName = "Network information unavailable"; }
        }

        private static void ReadSystemDrive(PerformanceSnapshot snapshot)
        {
            try
            {
                string root = Path.GetPathRoot(Environment.SystemDirectory);
                DriveInfo drive = new DriveInfo(root);
                snapshot.SystemDriveName = root.TrimEnd(Path.DirectorySeparatorChar);
                snapshot.SystemDriveTotalBytes = drive.TotalSize;
                snapshot.SystemDriveFreeBytes = drive.AvailableFreeSpace;
            }
            catch (IOException) { snapshot.SystemDriveName = "System drive"; }
            catch (UnauthorizedAccessException) { snapshot.SystemDriveName = "System drive"; }
        }

        private static PerformanceCounter CreateCounter(string category, string counter, string instance)
        {
            try { return new PerformanceCounter(category, counter, instance, true); }
            catch (InvalidOperationException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static float ReadCounter(PerformanceCounter counter)
        {
            if (counter == null) return 0f;
            try { return counter.NextValue(); }
            catch (InvalidOperationException) { return 0f; }
            catch (UnauthorizedAccessException) { return 0f; }
        }

        private static float ClampPercent(float value) { return Math.Min(100f, Math.Max(0f, value)); }

        private static int ToInt(object value)
        {
            if (value == null) return 0;
            int result;
            return int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out result) ? result : 0;
        }

        private static void DisposeCounter(PerformanceCounter counter)
        {
            if (counter != null) counter.Dispose();
        }
    }
}
