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
        private async void LoadHardwareDetails()
        {
            try
            {
                hardwareDetails = await monitor.GetHardwareDetailsAsync();
                if (IsDisposed || Disposing) return;
                ApplyHardwareDetails();
            }
            catch (Exception exception)
            {
                if (memoryModulesLabel != null)
                    memoryModulesLabel.Text = "Hardware inventory unavailable: " + exception.Message;
            }
        }

        private void ApplyHardwareDetails()
        {
            if (hardwareDetails == null) return;

            if (hardwareCaption != null) hardwareCaption.Text = hardwareDetails.ProcessorName;

            string topology = hardwareDetails.PhysicalCores > 0
                ? string.Format("{0} physical cores  •  {1} logical processors",
                    hardwareDetails.PhysicalCores, hardwareDetails.LogicalProcessors)
                : string.Format("{0} logical processors", hardwareDetails.LogicalProcessors);
            string maximumClock = hardwareDetails.MaxClockMhz > 0
                ? string.Format("{0:0.00} GHz", hardwareDetails.MaxClockMhz / 1000d)
                : "Not reported";

            if (clockDetail != null)
                clockDetail.Text = string.Format("{0}  •  Maximum clock: {1}", topology, maximumClock);

            if (clockReferenceRow != null)
            {
                clockReferenceRow.Value = maximumClock;
                clockReferenceRow.Description = topology + "  •  Maximum reported processor clock";
            }

            if (moduleCountRow != null)
            {
                moduleCountRow.Value = hardwareDetails.MemoryModules.Count == 1
                    ? "1 module"
                    : string.Format("{0} modules", hardwareDetails.MemoryModules.Count);
                moduleCountRow.Description = hardwareDetails.MemoryModules.Count == 0
                    ? "Physical module information is not available from system firmware"
                    : "Physical DIMMs detected from the system hardware inventory";
            }

            if (memoryModulesLabel == null) return;

            if (hardwareDetails.MemoryModules.Count == 0)
            {
                memoryModulesLabel.Text = "Physical memory-slot details are not exposed by this computer's firmware.";
                return;
            }

            string modules = string.Join(Environment.NewLine, hardwareDetails.MemoryModules.Select(module =>
                string.Format("{0}  •  {1}  •  {2}{3}", module.Bank, module.Capacity, module.Speed,
                    string.IsNullOrWhiteSpace(module.Manufacturer) ? string.Empty : "  •  " + module.Manufacturer)));
            // DIMM count alone does not tell us whether the motherboard is using dual-channel mode.
            string channelNote = hardwareDetails.MemoryModules.Count >= 2
                ? "Multiple memory modules detected; channel mode must be confirmed by the motherboard firmware."
                : "One installed module detected; memory-channel mode depends on the motherboard.";
            memoryModulesLabel.Text = modules + Environment.NewLine + Environment.NewLine + channelNote;
        }
    }
}
