using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using perfCheck.Common.Compute;
using perfCheck.Common.Graphical;
using perfCheck.Common.Monitoring;
using perfCheck.Common.Tasks;

namespace perfCheck
{
    public partial class mainInterface
    {
        private void RefreshMetrics()
        {
            if (monitor == null) return;
            try
            {
                latestSnapshot = monitor.Capture();
                ApplySnapshot(latestSnapshot, true);

                // Enumerating every process is heavier than reading the one-second hardware counters.
                if (currentSection == "tasks" && ++taskRefreshTicks >= 3)
                {
                    taskRefreshTicks = 0;
                    RefreshTaskListAsync();
                }
            }
            catch (Exception exception)
            {
                if (statusDetail != null)
                    statusDetail.Text = "A performance sample could not be read: " + exception.Message;
            }
        }

        private void ApplySnapshot(PerformanceSnapshot snapshot, bool appendHistory)
        {
            ulong usedMemory = snapshot.TotalMemoryBytes - snapshot.AvailableMemoryBytes;
            string usedMemoryText = UnitFormatter.FormatBytes(usedMemory);
            string totalMemoryText = UnitFormatter.FormatBytes(snapshot.TotalMemoryBytes);
            string availableMemoryText = UnitFormatter.FormatBytes(snapshot.AvailableMemoryBytes);
            string cpuPercent = string.Format("{0:0}%", snapshot.CpuUsage);
            string ramPercent = string.Format("{0:0}%", snapshot.MemoryPercent);
            string download = UnitFormatter.FormatBytes(snapshot.DownloadBytesPerSecond) + "/s";
            string upload = UnitFormatter.FormatBytes(snapshot.UploadBytesPerSecond) + "/s";
            string linkSpeed = UnitFormatter.FormatLinkSpeed(snapshot.NetworkLinkSpeed);

            if (processorHeading != null) processorHeading.Text = cpuPercent;
            if (processorDetail != null) processorDetail.Text = snapshot.ProcessorName;
            if (processorGraph != null && appendHistory) processorGraph.AddSample(snapshot.CpuUsage);

            if (memoryHeading != null) memoryHeading.Text = ramPercent;
            if (memoryDetail != null) memoryDetail.Text = string.Format("{0} of {1} in use", usedMemoryText, totalMemoryText);
            if (memoryGraph != null && appendHistory) memoryGraph.AddSample(snapshot.MemoryPercent);

            if (cpuRow != null)
            {
                cpuRow.Value = cpuPercent;
                cpuRow.Description = string.Format("{0} logical processors  •  {1}",
                    snapshot.CoreUsage.Length, snapshot.ProcessorName);
            }

            if (memoryRow != null)
            {
                memoryRow.Value = usedMemoryText + " / " + totalMemoryText;
                memoryRow.Description = string.Format("{0} available  •  {1} utilization", availableMemoryText, ramPercent);
            }

            if (availableMemoryRow != null)
            {
                availableMemoryRow.Value = availableMemoryText;
                availableMemoryRow.Description = string.Format("{0} total physical memory  •  {1} currently in use",
                    totalMemoryText, usedMemoryText);
            }

            // Windows exposes a performance-state percentage, not a direct live clock reading.
            double estimatedClockMhz = snapshot.ProcessorPerformance > 0 && snapshot.BaseClockMhz > 0
                ? snapshot.BaseClockMhz * snapshot.ProcessorPerformance / 100d : snapshot.BaseClockMhz;
            string currentClock = estimatedClockMhz > 0
                ? string.Format("{0:0.00} GHz", estimatedClockMhz / 1000d) : "Not reported";
            string referenceClock = snapshot.BaseClockMhz > 0
                ? string.Format("{0:0.00} GHz", snapshot.BaseClockMhz / 1000d) : "Not reported";

            if (clockRow != null)
            {
                clockRow.Value = currentClock;
                clockRow.Description = snapshot.BaseClockMhz > 0
                    ? string.Format("Reference clock {0}  •  {1}", referenceClock,
                        snapshot.ProcessorPerformance > 0
                            ? "current speed estimated from processor performance"
                            : "current clock unavailable")
                    : "Processor clock information unavailable";
            }

            if (clockReferenceRow != null && hardwareDetails == null)
            {
                clockReferenceRow.Value = referenceClock;
                clockReferenceRow.Description = "Reference clock reported by the system processor inventory";
            }

            if (clockPageDetail != null)
                clockPageDetail.Text = string.Format("Current speed {0}  •  Reference speed {1}  •  Performance state {2}",
                    currentClock, referenceClock,
                    snapshot.ProcessorPerformance > 0
                        ? string.Format("{0:0}%", snapshot.ProcessorPerformance)
                        : "Not reported");

            string driveFree = UnitFormatter.FormatBytes(snapshot.SystemDriveFreeBytes);
            string driveTotal = UnitFormatter.FormatBytes(snapshot.SystemDriveTotalBytes);
            string diskThroughput = UnitFormatter.FormatBytes(snapshot.DiskBytesPerSecond) + "/s";

            if (diskRow != null)
            {
                diskRow.Value = string.Format("{0:0}%  •  {1}", snapshot.DiskUsage, diskThroughput);
                diskRow.Description = snapshot.SystemDriveTotalBytes > 0
                    ? string.Format("{0}  •  {1} free of {2}", snapshot.SystemDriveName, driveFree, driveTotal)
                    : "System drive throughput and active time";
            }

            if (capacityRow != null)
            {
                capacityRow.Value = snapshot.SystemDriveTotalBytes > 0 ? driveFree + " free" : "Not reported";
                capacityRow.Description = snapshot.SystemDriveTotalBytes > 0
                    ? string.Format("{0}  •  {1} total capacity", snapshot.SystemDriveName, driveTotal)
                    : "System-drive capacity is unavailable";
            }

            if (storageHeading != null) storageHeading.Text = string.Format("{0:0}%", snapshot.DiskUsage);
            if (storageDetail != null)
                storageDetail.Text = string.Format("{0}  •  {1} transfer throughput", snapshot.SystemDriveName, diskThroughput);
            if (storageGraph != null && appendHistory) storageGraph.AddSample(snapshot.DiskUsage);

            if (networkRow != null)
            {
                networkRow.Value = currentSection == "network" ? linkSpeed : "↓ " + download;
                networkRow.Description = string.Format("{0}  •  Download {1}  •  Upload {2}",
                    snapshot.NetworkName, download, upload);
            }

            if (downloadRow != null)
            {
                downloadRow.Value = download;
                downloadRow.Description = snapshot.NetworkName + "  •  Data received per second";
            }

            if (uploadRow != null)
            {
                uploadRow.Value = upload;
                uploadRow.Description = snapshot.NetworkName + "  •  Data sent per second";
            }

            if (linkRow != null)
            {
                linkRow.Value = linkSpeed;
                linkRow.Description = snapshot.NetworkName + "  •  Negotiated adapter link speed";
            }

            if (networkDetail != null)
                networkDetail.Text = string.Format("{0}  •  ↓ {1}  ↑ {2}  •  Link {3}",
                    snapshot.NetworkName, download, upload, linkSpeed);
            if (networkGraph != null && appendHistory)
                networkGraph.AddSample(snapshot.DownloadBytesPerSecond + snapshot.UploadBytesPerSecond);

            if (coreGrid != null) coreGrid.SetValues(snapshot.CoreUsage);

            // Evaluate once so the message, color, badge, and mini graph cannot disagree.
            HealthState health = HealthState.Evaluate(snapshot.CpuUsage, snapshot.MemoryPercent);
            Color healthColor = health.Severity == HealthSeverity.Critical
                ? Render.Red
                : health.Severity == HealthSeverity.Elevated ? Render.Orange : Render.Green;
            string healthMessage = health.Message;
            if (statusTitle != null)
            {
                statusTitle.Text = healthMessage;
                statusTitle.ForeColor = healthColor == Render.Green ? Render.Text : healthColor;
            }

            if (statusIcon != null) statusIcon.ForeColor = healthColor;
            if (statusLiveBadge != null)
            {
                bool memoryHigh = health.MemoryElevated;
                bool cpuHigh = health.CpuElevated;

                if (memoryHigh && !cpuHigh)
                    statusLiveBadge.Text = "RAM: " + ramPercent;
                else if (cpuHigh && !memoryHigh)
                    statusLiveBadge.Text = "CPU: " + cpuPercent;
                else
                    statusLiveBadge.Text = string.Format("RAM: {0}  |  CPU: {1}", ramPercent, cpuPercent);

                statusLiveBadge.ForeColor = healthColor;
            }

            if (statusDetail != null)
                statusDetail.Text = string.Format("CPU {0}  •  RAM {1}", cpuPercent, ramPercent);

            if (statusSparkline != null && appendHistory)
                statusSparkline.AddSample(snapshot.CpuUsage, snapshot.MemoryPercent,
                    health.CpuElevated, health.MemoryElevated, healthColor);

            if (footerLabel != null)
                footerLabel.Text = string.Format("System uptime: {0}d {1}h {2}m  •  Refresh interval: 1 second  •  {3}",
                    snapshot.Uptime.Days, snapshot.Uptime.Hours, snapshot.Uptime.Minutes, Environment.MachineName);
        }
    }
}
