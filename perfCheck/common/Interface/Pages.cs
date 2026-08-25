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
        private async void ShowPage(string section)
        {
            if (section == currentSection || pageChangeInProgress) return;

            pageChangeInProgress = true;
            ShowContentLoading();
            try
            {
                await Task.Yield();

                dashboard.SuspendLayout();
                try
                {
                    // Pages own their controls; keep the persistent sidebar outside this cleanup.
                    Control[] previousControls = dashboard.Controls.Cast<Control>().ToArray();
                    dashboard.Controls.Clear();
                    dashboard.RowStyles.Clear();
                    dashboard.RowCount = 0;
                    metricRows.Clear();
                    overviewDetailSections.Clear();
                    ResetPageControls();
                    foreach (Control control in previousControls) control.Dispose();

                    currentSection = section;
                    switch (section)
                    {
                        case "processor": PopulateProcessorPage(); break;
                        case "memory": PopulateMemoryPage(); break;
                        case "clock": PopulateClockPage(); break;
                        case "storage": PopulateStoragePage(); break;
                        case "network": PopulateNetworkPage(); break;
                        case "tasks": PopulateTasksPage(); break;
                        case "hardware": PopulateHardwarePage(); break;
                        case "attributions": PopulateAttributionsPage(); break;
                        default: PopulateOverview(); break;
                    }

                    ApplyHardwareDetails();
                    // Fill the new page immediately without adding a duplicate point to its graphs.
                    if (latestSnapshot != null) ApplySnapshot(latestSnapshot, false);
                    scrollArea.AutoScrollPosition = new Point(0, 0);
                }
                finally
                {
                    dashboard.ResumeLayout(true);
                }

                // Keep the process table covered until its first background scan has completed.
                if (section == "tasks") await RefreshTaskListCoreAsync();
            }
            finally
            {
                HideContentLoading();
                pageChangeInProgress = false;
            }
        }

        private void ResetPageControls()
        {
            processorHeading = null;
            memoryHeading = null;
            processorDetail = null;
            memoryDetail = null;
            clockDetail = null;
            networkDetail = null;
            storageHeading = null;
            storageDetail = null;
            clockPageDetail = null;
            hardwareCaption = null;
            memoryModulesLabel = null;
            footerLabel = null;
            processorGraph = null;
            memoryGraph = null;
            networkGraph = null;
            storageGraph = null;
            coreGrid = null;
            cpuRow = null;
            memoryRow = null;
            clockRow = null;
            diskRow = null;
            networkRow = null;
            downloadRow = null;
            uploadRow = null;
            linkRow = null;
            capacityRow = null;
            availableMemoryRow = null;
            moduleCountRow = null;
            clockReferenceRow = null;
            processorDetailsCard = null;
            memoryDetailsCard = null;
            networkDetailsCard = null;
            clockDetailsCard = null;
            storageDetailsCard = null;
            taskGrid = null;
            taskSummary = null;
            taskSelectionStatus = null;
            taskSearchBox = null;
            endTaskButton = null;
            refreshTasksButton = null;
            expandedTaskGroups.Clear();
            taskGroupOrder.Clear();
            taskSortColumn = "CPU";
            taskSortDescending = true;
            taskRefreshTicks = 0;
        }

        private void PopulateProcessorPage()
        {
            AddDashboardControl(CreatePageHeading("Processor", "Detailed CPU utilization, topology, and logical core activity"), 0, 12);
            RoundedPanel chart = CreateGraphCard("PROCESSOR UTILIZATION", Render.Blue,
                out processorHeading, out processorDetail, out processorGraph);
            chart.Height = 290;
            AddDashboardControl(chart, 0, 18);
            AddDashboardControl(CreateSectionHeading("Processor information", "Live readings from every logical processor"), 0, 10);
            cpuRow = AddMetric("▦", "Total processor utilization", "CPU load across every logical processor", Render.Blue);
            clockRow = AddMetric("◷", "Current processor clock", "Current performance state and reference speed", Render.Orange);
            processorDetailsCard = CreateProcessorDetails();
            AddDashboardControl(processorDetailsCard, 12, 9);
            AddFooter();
        }

        private void PopulateMemoryPage()
        {
            AddDashboardControl(CreatePageHeading("Memory", "Physical memory usage, available capacity, modules, and configured speeds"), 0, 12);
            RoundedPanel chart = CreateGraphCard("MEMORY UTILIZATION", Render.Purple,
                out memoryHeading, out memoryDetail, out memoryGraph);
            chart.Height = 290;
            AddDashboardControl(chart, 0, 18);
            AddDashboardControl(CreateSectionHeading("Memory information", "Physical RAM capacity and hardware configuration"), 0, 10);
            memoryRow = AddMetric("▤", "Memory in use", "Used physical memory and total installed capacity", Render.Purple);
            availableMemoryRow = AddMetric("◫", "Available memory", "Physical memory immediately available to the system", Render.Green);
            moduleCountRow = AddMetric("☷", "Installed memory modules", "Detected physical DIMM slots and configured transfer rates", Render.Blue);
            memoryDetailsCard = CreateMemoryDetails();
            AddDashboardControl(memoryDetailsCard, 12, 9);
            AddFooter();
        }

        private void PopulateClockPage()
        {
            AddDashboardControl(CreatePageHeading("Clock speeds", "Processor frequency, reference clocks, and current performance state"), 0, 12);
            clockRow = AddMetric("◷", "Current processor speed", "Estimated from the current processor performance state", Render.Orange);
            clockReferenceRow = AddMetric("▦", "Processor reference clock", "Reported processor reference and maximum clock information", Render.Blue);
            clockDetailsCard = CreateClockDetails();
            AddDashboardControl(clockDetailsCard, 8, 16);
            RoundedPanel chart = CreateGraphCard("PROCESSOR LOAD", Render.Blue,
                out processorHeading, out processorDetail, out processorGraph);
            chart.Height = 255;
            AddDashboardControl(chart, 0, 16);
            processorDetailsCard = CreateProcessorDetails();
            AddDashboardControl(processorDetailsCard, 0, 9);
            AddFooter();
        }

        private void PopulateStoragePage()
        {
            AddDashboardControl(CreatePageHeading("Storage", "System-drive activity, transfer rates, and available capacity"), 0, 12);
            storageDetailsCard = CreateGraphCard("DISK ACTIVE TIME", Render.Green,
                out storageHeading, out storageDetail, out storageGraph);
            storageDetailsCard.Height = 290;
            AddDashboardControl(storageDetailsCard, 0, 18);
            AddDashboardControl(CreateSectionHeading("Storage information", "Live throughput and system-drive capacity"), 0, 10);
            diskRow = AddMetric("▣", "Drive activity", "Combined disk active time and transfer throughput", Render.Green);
            capacityRow = AddMetric("▤", "System drive capacity", "Available space and total storage capacity", Render.Blue);
            AddFooter();
        }

        private void PopulateNetworkPage()
        {
            AddDashboardControl(CreatePageHeading("Network", "Detailed adapter throughput, connection speed, uploads, and downloads"), 0, 12);
            networkDetailsCard = CreateNetworkDetails();
            networkDetailsCard.Height = 310;
            AddDashboardControl(networkDetailsCard, 0, 18);
            AddDashboardControl(CreateSectionHeading("Connection details", "Current activity on the preferred network adapter"), 0, 10);
            networkRow = AddMetric("⇅", "Active network adapter", "The adapter currently selected for live network monitoring", Render.Blue);
            downloadRow = AddMetric("↓", "Download throughput", "Traffic received during the most recent sample", Render.Green);
            uploadRow = AddMetric("↑", "Upload throughput", "Traffic sent during the most recent sample", Render.Orange);
            linkRow = AddMetric("◉", "Negotiated connection speed", "Reported link speed of the active network adapter", Render.Purple);
            AddFooter();
        }

        private void PopulateHardwarePage()
        {
            AddDashboardControl(CreatePageHeading("Hardware details", "Processor topology, installed memory, and system-drive information"), 0, 12);
            AddDashboardControl(CreateSectionHeading("Processor", "Physical cores, logical processors, and current utilization"), 0, 10);
            cpuRow = AddMetric("▦", "Processor", "Processor model and live utilization", Render.Blue);
            processorDetailsCard = CreateProcessorDetails();
            AddDashboardControl(processorDetailsCard, 5, 18);
            AddDashboardControl(CreateSectionHeading("Memory", "Installed physical modules, capacities, and transfer rates"), 0, 10);
            memoryRow = AddMetric("▤", "Installed memory", "Physical memory capacity and current usage", Render.Purple);
            memoryDetailsCard = CreateMemoryDetails();
            AddDashboardControl(memoryDetailsCard, 5, 18);
            AddDashboardControl(CreateSectionHeading("Storage", "Operating-system drive and available capacity"), 0, 10);
            capacityRow = AddMetric("▣", "System drive", "Available space and total drive capacity", Render.Green);
            AddFooter();
        }
    }
}
