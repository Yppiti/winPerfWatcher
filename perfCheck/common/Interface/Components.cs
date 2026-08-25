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
        private void AddFooter()
        {
            footerLabel = CreateLabel("Collecting system information…", 8.7f, Render.Muted);
            footerLabel.Height = 36;
            footerLabel.TextAlign = ContentAlignment.MiddleLeft;
            AddDashboardControl(footerLabel, 12, 0);
        }

        private Control CreatePageHeading(string title, string description)
        {
            Panel container = new Panel { Height = 75 };
            Label heading = CreateLabel(title, 24f, Render.Text, true);
            heading.Dock = DockStyle.Top;
            heading.Height = 48;
            Label subtitle = CreateLabel(description, 9.5f, Render.Muted);
            subtitle.Dock = DockStyle.Top;
            subtitle.Height = 24;
            container.Controls.Add(subtitle);
            container.Controls.Add(heading);
            return container;
        }

        private RoundedPanel CreateGraphCard(string title, Color accent, out Label value,
            out Label description, out HistoryGraph graph)
        {
            RoundedPanel card = new RoundedPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 9) };
            Label caption = CreateLabel(title, 8.2f, accent, true);
            caption.Dock = DockStyle.Top;
            caption.Height = 20;
            value = CreateLabel("—", 21f, Render.Text, true);
            value.Dock = DockStyle.Top;
            value.Height = 38;
            description = CreateLabel("Waiting for first sample", 8.2f, Render.Muted);
            description.Dock = DockStyle.Top;
            description.Height = 23;
            graph = new HistoryGraph(accent) { Dock = DockStyle.Fill };
            card.Controls.Add(graph);
            card.Controls.Add(description);
            card.Controls.Add(value);
            card.Controls.Add(caption);
            return card;
        }

        private Control CreateSectionHeading(string title, string description)
        {
            Panel section = new Panel { Height = 54 };
            Label heading = CreateLabel(title, 12f, Render.Text, true);
            heading.Dock = DockStyle.Top;
            heading.Height = 28;
            Label detail = CreateLabel(description, 8.5f, Render.Muted);
            detail.Dock = DockStyle.Top;
            detail.Height = 21;
            section.Controls.Add(detail);
            section.Controls.Add(heading);
            return section;
        }

        private MetricRow AddMetric(string icon, string title, string description, Color accent)
        {
            MetricRow row = new MetricRow(icon, title, description, accent);
            metricRows.Add(row);
            AddDashboardControl(row, 0, 6);
            return row;
        }

        private RoundedPanel CreateProcessorDetails()
        {
            RoundedPanel card = new RoundedPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(100, 158), Padding = new Padding(17, 14, 17, 13) };
            TableLayoutPanel layout = CreateDetailLayout();
            hardwareCaption = CreateLabel("Processor details", 11f, Render.Text, true);
            hardwareCaption.AutoSize = true;
            AddDetail(layout, hardwareCaption, 0, 6);
            clockDetail = CreateLabel("Detecting processor clock and topology…", 8.8f, Render.Muted);
            clockDetail.AutoSize = true;
            AddDetail(layout, clockDetail, 0, 12);
            Label coreHeading = CreateLabel("LOGICAL PROCESSOR UTILIZATION", 8f, Render.Blue, true);
            coreHeading.AutoSize = true;
            AddDetail(layout, coreHeading, 0, 7);
            coreGrid = new CoreUsageGrid { Dock = DockStyle.Top, Height = 88 };
            AddDetail(layout, coreGrid, 0, 0);
            card.Controls.Add(layout);
            return card;
        }

        private RoundedPanel CreateMemoryDetails()
        {
            RoundedPanel card = new RoundedPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(100, 112), Padding = new Padding(17, 15, 17, 13) };
            TableLayoutPanel layout = CreateDetailLayout();
            Label heading = CreateLabel("Installed memory modules", 11f, Render.Text, true);
            heading.AutoSize = true;
            AddDetail(layout, heading, 0, 7);
            memoryModulesLabel = CreateLabel("Reading DIMM slots and configured memory speeds…", 8.8f, Render.Muted);
            memoryModulesLabel.AutoSize = true;
            memoryModulesLabel.MaximumSize = new Size(850, 0);
            AddDetail(layout, memoryModulesLabel, 0, 0);
            card.Controls.Add(layout);
            return card;
        }

        private RoundedPanel CreateNetworkDetails()
        {
            RoundedPanel card = new RoundedPanel { Height = 200, Padding = new Padding(17, 13, 17, 10) };
            Label heading = CreateLabel("Network throughput", 11f, Render.Text, true);
            heading.Dock = DockStyle.Top;
            heading.Height = 28;
            networkDetail = CreateLabel("Discovering the active network adapter…", 8.7f, Render.Muted);
            networkDetail.Dock = DockStyle.Top;
            networkDetail.Height = 24;
            networkGraph = new HistoryGraph(Render.Green) { Dock = DockStyle.Fill, AutoScaleValues = true };
            card.Controls.Add(networkGraph);
            card.Controls.Add(networkDetail);
            card.Controls.Add(heading);
            return card;
        }

        private RoundedPanel CreateClockDetails()
        {
            RoundedPanel card = new RoundedPanel { Height = 106, Padding = new Padding(17, 15, 17, 12) };
            Label heading = CreateLabel("Processor frequency information", 11f, Render.Text, true);
            heading.Dock = DockStyle.Top;
            heading.Height = 29;
            clockPageDetail = CreateLabel("Collecting processor reference clocks and current performance state…",
                8.8f, Render.Muted);
            clockPageDetail.Dock = DockStyle.Fill;
            card.Controls.Add(clockPageDetail);
            card.Controls.Add(heading);
            return card;
        }

        private static TableLayoutPanel CreateDetailLayout()
        {
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 0, Margin = new Padding(0) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            return layout;
        }

        private static void AddDetail(TableLayoutPanel layout, Control control, int top, int bottom)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            control.Margin = new Padding(0, top, 0, bottom);
            if (!control.AutoSize) control.Dock = DockStyle.Top;
            layout.Controls.Add(control, 0, row);
        }

        private void AddDashboardControl(Control control, int topMargin, int bottomMargin)
        {
            int row = dashboard.RowCount++;
            dashboard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            control.Margin = new Padding(0, topMargin, 0, bottomMargin);
            control.Dock = DockStyle.Top;
            dashboard.Controls.Add(control, 0, row);
        }

        private static Label CreateLabel(string text, float size, Color color, bool bold = false)
        {
            return new Label { Text = text, ForeColor = color, BackColor = Color.Transparent,
                Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size,
                    bold ? FontStyle.Bold : FontStyle.Regular), AutoEllipsis = true };
        }
    }
}
