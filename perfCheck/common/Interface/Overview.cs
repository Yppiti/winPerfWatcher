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
        private void PopulateOverview()
        {
            AddDashboardControl(CreatePageHeading("System performance",
                "Expand a category to see its live graphs and hardware details"), 0, 12);
            AddDashboardControl(CreateSectionHeading("Performance metrics", "Choose the details you want to see"), 0, 10);

            cpuRow = AddMetric("▦", "Processor utilization", "CPU load across every logical processor", Render.Blue);
            RoundedPanel processorChart = CreateGraphCard("PROCESSOR", Render.Blue,
                out processorHeading, out processorDetail, out processorGraph);
            processorChart.Height = 230;
            processorDetailsCard = CreateProcessorDetails();
            AddOverviewDetails(cpuRow, Render.Blue, "PROCESSOR DETAILS", true,
                processorChart, processorDetailsCard);

            memoryRow = AddMetric("▤", "Memory utilization",
                "Physical memory, available capacity, and installed modules", Render.Purple);
            RoundedPanel memoryChart = CreateGraphCard("MEMORY", Render.Purple,
                out memoryHeading, out memoryDetail, out memoryGraph);
            memoryChart.Height = 230;
            memoryDetailsCard = CreateMemoryDetails();
            AddOverviewDetails(memoryRow, Render.Purple, "MEMORY DETAILS", false,
                memoryChart, memoryDetailsCard);

            clockRow = AddMetric("◷", "Clock speeds",
                "Processor base clock and current performance state", Render.Orange);
            clockDetailsCard = CreateClockDetails();
            AddOverviewDetails(clockRow, Render.Orange, "CLOCK SPEED DETAILS", false,
                clockDetailsCard);

            diskRow = AddMetric("▣", "Storage performance",
                "System drive utilization, throughput, and capacity", Render.Green);
            storageDetailsCard = CreateGraphCard("STORAGE ACTIVITY", Render.Green,
                out storageHeading, out storageDetail, out storageGraph);
            storageDetailsCard.Height = 230;
            AddOverviewDetails(diskRow, Render.Green, "STORAGE DETAILS", false,
                storageDetailsCard);

            networkRow = AddMetric("⇅", "Network performance",
                "Active adapter download, upload, and negotiated link speed", Render.Blue);
            networkDetailsCard = CreateNetworkDetails();
            AddOverviewDetails(networkRow, Render.Blue, "NETWORK DETAILS", false,
                networkDetailsCard);

            AddFooter();
        }

        private void AddOverviewDetails(MetricRow owner, Color accent, string title,
            bool initiallyExpanded, params Control[] details)
        {
            AccordionDetailsPanel container = new AccordionDetailsPanel(accent);
            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 0,
                Margin = new Padding(0),
                Padding = new Padding(0, 0, 0, 2)
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            Panel heading = new Panel { Height = 41, Dock = DockStyle.Top };
            Label titleLabel = CreateLabel(title, 8.2f, accent, true);
            titleLabel.Dock = DockStyle.Top;
            titleLabel.Height = 20;
            Label helpLabel = CreateLabel("Select HIDE on the category above to collapse this section",
                8f, Render.Muted);
            helpLabel.Dock = DockStyle.Top;
            helpLabel.Height = 18;
            heading.Controls.Add(helpLabel);
            heading.Controls.Add(titleLabel);
            AddAccordionDetail(content, heading, 0, 6);

            for (int index = 0; index < details.Length; index++)
                AddAccordionDetail(content, details[index], 0,
                    index == details.Length - 1 ? 0 : 8);

            container.Controls.Add(content);
            owner.Expandable = true;
            owner.Expanded = initiallyExpanded;
            container.Visible = initiallyExpanded;
            overviewDetailSections.Add(owner, container);
            AddDashboardControl(container, 0, 9);
            owner.Click += delegate { ToggleOverviewSection(owner, container); };
        }

        private static void AddAccordionDetail(TableLayoutPanel layout, Control control,
            int topMargin, int bottomMargin)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            control.Margin = new Padding(0, topMargin, 0, bottomMargin);
            control.Dock = DockStyle.Top;
            layout.Controls.Add(control, 0, row);
        }

        private void ToggleOverviewSection(MetricRow row, params Control[] sections)
        {
            if (row == null) return;

            bool expanded = !row.Expanded;
            row.Expanded = expanded;
            dashboard.SuspendLayout();
            try
            {
                foreach (Control section in sections)
                {
                    if (section != null) section.Visible = expanded;
                }
            }
            finally
            {
                dashboard.ResumeLayout(true);
            }

            if (expanded) scrollArea.ScrollControlIntoView(row);
        }
    }
}
