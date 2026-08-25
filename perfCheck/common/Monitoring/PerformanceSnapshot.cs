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
    internal sealed class PerformanceSnapshot
    {
        internal float CpuUsage;
        internal float[] CoreUsage;
        internal ulong TotalMemoryBytes;
        internal ulong AvailableMemoryBytes;
        internal float DiskUsage;
        internal float DiskBytesPerSecond;
        internal long DownloadBytesPerSecond;
        internal long UploadBytesPerSecond;
        internal long NetworkLinkSpeed;
        internal string NetworkName;
        internal string ProcessorName;
        internal int BaseClockMhz;
        internal float ProcessorPerformance;
        internal TimeSpan Uptime;
        internal string SystemDriveName;
        internal long SystemDriveTotalBytes;
        internal long SystemDriveFreeBytes;

        internal float MemoryPercent
        {
            get { return TotalMemoryBytes == 0 ? 0f :
                (float)(TotalMemoryBytes - AvailableMemoryBytes) / TotalMemoryBytes * 100f; }
        }
    }
}
