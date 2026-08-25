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
        private void BuildInterface()
        {
            BackColor = Render.Window;
            Controls.Add(BuildContentArea());
            Controls.Add(BuildSidebar());
        }

        private Control BuildSidebar()
        {
            Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 254, BackColor = Render.Sidebar,
                Padding = new Padding(15, 20, 15, 15) };
            Label footer = new Label { Dock = DockStyle.Bottom, Height = 49,
                Text = "Made with ❤️ by Yppiti", Font = new Font("Segoe UI", 8f),
                ForeColor = Render.Muted, TextAlign = ContentAlignment.BottomLeft };
            FlowLayoutPanel navigation = new FlowLayoutPanel { Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoScroll = true, Padding = new Padding(0, 10, 0, 0) };

            AddNavigation(navigation, "⌂", "Overview", Render.Blue, "overview");
            AddNavigation(navigation, "▦", "Processor", Render.Blue, "processor");
            AddNavigation(navigation, "▤", "Memory", Render.Purple, "memory");
            AddNavigation(navigation, "◷", "Clock speeds", Render.Orange, "clock");
            AddNavigation(navigation, "▣", "Storage", Render.Green, "storage");
            AddNavigation(navigation, "⇅", "Network", Render.Blue, "network");
            AddNavigation(navigation, "☰", "Task manager", Render.Orange, "tasks");
            AddNavigation(navigation, "☷", "Hardware details", Render.Purple, "hardware");

            Label appTitle = CreateLabel("Performance Watcher", 10.5f, Render.Text, true);
            appTitle.Dock = DockStyle.Top;
            appTitle.Height = 36;
            Control sidebarStatus = CreateSidebarStatusCard();
            sidebarStatus.Dock = DockStyle.Bottom;
            sidebar.Controls.Add(navigation);
            sidebar.Controls.Add(sidebarStatus);
            sidebar.Controls.Add(footer);
            sidebar.Controls.Add(appTitle);
            return sidebar;
        }

        private void AddNavigation(FlowLayoutPanel container, string symbol, string title, Color accent, string section)
        {
            NavigationItem item = new NavigationItem(symbol, title, accent)
            {
                Width = 205, Margin = new Padding(0, 0, 0, 3), Selected = section == "overview", Tag = section
            };
            item.Click += delegate
            {
                if (pageChangeInProgress) return;
                SelectNavigation(section);
                ShowPage(section);
            };
            navigationItems.Add(item);
            container.Controls.Add(item);
        }

        private Control BuildContentArea()
        {
            Panel content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32, 16, 24, 12),
                BackColor = Render.Window };
            Panel topBar = new Panel { Dock = DockStyle.Top, Height = 49 };
            RoundedPanel searchBox = new RoundedPanel { Width = 360, Height = 35,
                Padding = new Padding(10, 5, 8, 3), BackColor = Render.Card };
            TextBox search = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None,
                BackColor = Render.Card, ForeColor = Render.Muted,
                Font = new Font("Segoe UI", 10f), Text = "Find a performance metric" };
            globalSearchBox = search;
            search.GotFocus += delegate
            {
                if (search.Text == "Find a performance metric") { search.Clear(); search.ForeColor = Render.Text; }
                else UpdateSearchSuggestions(search.Text);
            };
            search.LostFocus += delegate
            {
                if (string.IsNullOrWhiteSpace(search.Text))
                {
                    search.Text = "Find a performance metric";
                    search.ForeColor = Render.Muted;
                }

                // Let a suggestion's click run before the search box's focus loss closes the popup.
                if (IsHandleCreated)
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        if (searchSuggestionsPopup != null && !searchSuggestionsPopup.ContainsFocus)
                            HideSearchSuggestions();
                    }));
            };
            search.TextChanged += delegate
            {
                string query = search.Text == "Find a performance metric" ? string.Empty : search.Text;
                UpdateSearchSuggestions(query);
                if (query.StartsWith("about:", StringComparison.OrdinalIgnoreCase)) return;
                foreach (MetricRow row in metricRows)
                {
                    bool matches = string.IsNullOrWhiteSpace(query) ||
                        row.Title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        row.Description.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                    row.Visible = matches;

                    Control details;
                    if (overviewDetailSections.TryGetValue(row, out details))
                        details.Visible = matches && row.Expanded;
                }
            };
            search.KeyDown += HandleSearchKeyDown;
            Label searchIcon = CreateLabel("⌕", 15f, Render.Muted);
            searchIcon.Dock = DockStyle.Left;
            searchIcon.Width = 27;
            searchIcon.TextAlign = ContentAlignment.MiddleCenter;
            searchBox.Controls.Add(search);
            searchBox.Controls.Add(searchIcon);
            topBar.Controls.Add(searchBox);

            scrollArea = new Panel { Dock = DockStyle.Fill, AutoScroll = true,
                BackColor = Render.Window, Padding = new Padding(0, 0, 8, 14) };
            dashboard = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 0,
                Padding = new Padding(1, 0, 8, 12), BackColor = Render.Window };
            dashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            PopulateOverview();
            scrollArea.Controls.Add(dashboard);

            Panel viewport = new Panel { Dock = DockStyle.Fill, BackColor = Render.Window };
            contentLoadingOverlay = CreateContentLoadingOverlay();
            viewport.Controls.Add(contentLoadingOverlay);
            viewport.Controls.Add(scrollArea);
            contentLoadingOverlay.BringToFront();

            content.Controls.Add(viewport);
            content.Controls.Add(topBar);

            searchSuggestionsPopup = CreateSearchSuggestionsPopup();
            content.Controls.Add(searchSuggestionsPopup);
            content.Resize += delegate { PositionSearchSuggestions(content, topBar, searchBox); };
            PositionSearchSuggestions(content, topBar, searchBox);
            return content;
        }

        private Panel CreateContentLoadingOverlay()
        {
            Panel overlay = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Render.Window,
                Visible = false
            };

            TableLayoutPanel centeredLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Render.Window,
                ColumnCount = 1,
                RowCount = 3
            };
            centeredLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            centeredLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));
            centeredLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 103f));
            centeredLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));

            Panel messagePanel = new Panel { Dock = DockStyle.Fill, BackColor = Render.Window };
            Label loadingIcon = CreateLabel("◉", 25f, Render.Blue);
            loadingIcon.Dock = DockStyle.Top;
            loadingIcon.Height = 42;
            loadingIcon.TextAlign = ContentAlignment.MiddleCenter;

            Label loadingMessage = CreateLabel("Compiling metrics, one moment...", 12f, Render.Text, true);
            loadingMessage.Dock = DockStyle.Top;
            loadingMessage.Height = 34;
            loadingMessage.TextAlign = ContentAlignment.MiddleCenter;

            Label loadingDetail = CreateLabel("Preparing the latest performance information", 9f, Render.Muted);
            loadingDetail.Dock = DockStyle.Top;
            loadingDetail.Height = 25;
            loadingDetail.TextAlign = ContentAlignment.MiddleCenter;

            messagePanel.Controls.Add(loadingDetail);
            messagePanel.Controls.Add(loadingMessage);
            messagePanel.Controls.Add(loadingIcon);
            centeredLayout.Controls.Add(messagePanel, 0, 1);
            overlay.Controls.Add(centeredLayout);
            return overlay;
        }

        private void ShowContentLoading()
        {
            HideSearchSuggestions();
            contentLoadingOverlay.Visible = true;
            contentLoadingOverlay.BringToFront();

            // Draw the loading message before the new page starts creating its controls.
            contentLoadingOverlay.Refresh();
        }

        private void HideContentLoading()
        {
            if (!IsDisposed && !Disposing) contentLoadingOverlay.Visible = false;
        }

        private Control CreateSidebarStatusCard()
        {
            RoundedPanel card = new RoundedPanel { Height = 188, Padding = new Padding(13, 11, 13, 10) };

            Panel header = new Panel { Dock = DockStyle.Top, Height = 35 };
            statusIcon = CreateLabel("◉", 19f, Render.Green);
            statusIcon.Dock = DockStyle.Left;
            statusIcon.Width = 31;
            statusIcon.TextAlign = ContentAlignment.MiddleLeft;
            statusLiveBadge = CreateLabel("RAM: --%  |  CPU: --%", 7.4f, Render.Green, true);
            statusLiveBadge.Dock = DockStyle.Fill;
            statusLiveBadge.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(statusLiveBadge);
            header.Controls.Add(statusIcon);

            statusTitle = CreateLabel("System is running optimally", 9.1f, Render.Text, true);
            statusTitle.Dock = DockStyle.Top;
            statusTitle.Height = 39;
            statusTitle.TextAlign = ContentAlignment.MiddleLeft;
            statusDetail = CreateLabel("Preparing live performance counters…", 8.1f, Render.Muted);
            statusDetail.Dock = DockStyle.Top;
            statusDetail.Height = 37;
            statusDetail.TextAlign = ContentAlignment.TopLeft;
            statusSparkline = new StatusSparkline { Dock = DockStyle.Fill };

            card.Controls.Add(statusSparkline);
            card.Controls.Add(statusDetail);
            card.Controls.Add(statusTitle);
            card.Controls.Add(header);
            return card;
        }

        private void SelectNavigation(string section)
        {
            foreach (NavigationItem item in navigationItems) item.Selected = Convert.ToString(item.Tag) == section;
        }
    }
}
