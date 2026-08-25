using System.Collections.Generic;
using System.Linq;

namespace perfCheck.Common.Tasks
{
    internal sealed class TaskGroupInfo
    {
        internal string Name;
        internal List<RunningTaskInfo> Processes;

        internal float CpuUsage
        {
            get { return Processes.Sum(process => process.CpuUsage); }
        }

        internal long MemoryBytes
        {
            get { return Processes.Sum(process => process.MemoryBytes); }
        }

        internal int ThreadCount
        {
            get { return Processes.Sum(process => process.ThreadCount); }
        }

        internal RunningTaskInfo PrimaryProcess
        {
            get
            {
                return Processes.OrderByDescending(process => !string.IsNullOrWhiteSpace(process.WindowTitle))
                    .ThenByDescending(process => process.MemoryBytes)
                    .First();
            }
        }
    }
}
