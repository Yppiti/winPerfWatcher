using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace perfCheck.Common.Tasks
{
    internal sealed class RunningTaskInfo
    {
        internal int ProcessId;
        internal string Name;
        internal string ExecutablePath;
        internal string WindowTitle;
        internal float CpuUsage;
        internal long MemoryBytes;
        internal int ThreadCount;
        internal DateTime StartTimeUtc;
        internal bool IsProtected;
        internal string ProtectionReason;
    }
}
