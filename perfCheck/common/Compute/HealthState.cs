namespace perfCheck.Common.Compute
{
    internal enum HealthSeverity
    {
        Optimal,
        Elevated,
        Critical
    }

    internal sealed class HealthState
    {
        // Keep these in one place; the sidebar message, badge, and sparkline all use the same result.
        internal const float CpuHighThreshold = 70f;
        internal const float MemoryHighThreshold = 75f;
        internal const float CriticalThreshold = 90f;

        internal string Message { get; private set; }
        internal HealthSeverity Severity { get; private set; }
        internal bool CpuElevated { get; private set; }
        internal bool MemoryElevated { get; private set; }

        internal static HealthState Evaluate(float cpuUsage, float memoryUsage)
        {
            bool cpuHigh = cpuUsage >= CpuHighThreshold;
            bool cpuCritical = cpuUsage >= CriticalThreshold;
            bool memoryHigh = memoryUsage >= MemoryHighThreshold;
            bool memoryCritical = memoryUsage >= CriticalThreshold;

            HealthState state = new HealthState
            {
                CpuElevated = cpuHigh,
                MemoryElevated = memoryHigh
            };

            // A critical reading wins even when the other resource is only in the warning range.
            if (cpuCritical || memoryCritical)
            {
                state.Severity = HealthSeverity.Critical;
                if (cpuCritical && memoryCritical) state.Message = "RAM, CPU usage critical";
                else if (memoryCritical && cpuHigh) state.Message = "RAM critical; CPU usage high";
                else if (cpuCritical && memoryHigh) state.Message = "CPU critical; RAM usage high";
                else state.Message = memoryCritical ? "RAM usage critical" : "CPU usage critical";
                return state;
            }

            if (cpuHigh || memoryHigh)
            {
                state.Severity = HealthSeverity.Elevated;
                state.Message = cpuHigh && memoryHigh
                    ? "RAM, CPU usage a bit high"
                    : memoryHigh ? "RAM usage a bit high" : "CPU usage a bit high";
                return state;
            }

            state.Severity = HealthSeverity.Optimal;
            state.Message = "System is running optimally";
            return state;
        }
    }
}
