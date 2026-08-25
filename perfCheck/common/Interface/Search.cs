using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using perfCheck.Common.Graphical;

namespace perfCheck
{
    public partial class mainInterface
    {
        private sealed class SearchSuggestion
        {
            internal string Symbol;
            internal string Title;
            internal string Description;
            internal string Completion;
            internal string Section;
            internal string Keywords;
            internal Color Accent;
        }

        private RoundedPanel CreateSearchSuggestionsPopup()
        {
            return new RoundedPanel
            {
                Width = 410,
                Height = 10,
                Padding = new Padding(6),
                BackColor = Render.Card,
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
        }

        private void PositionSearchSuggestions(Panel content, Panel topBar, Control searchBox)
        {
            if (searchSuggestionsPopup == null) return;

            int availableWidth = content.ClientSize.Width - content.Padding.Horizontal;
            searchSuggestionsPopup.Width = Math.Max(180, Math.Min(410, availableWidth));
            searchSuggestionsPopup.Location = new Point(
                content.Padding.Left + searchBox.Left,
                topBar.Top + searchBox.Bottom + 5);
        }

        private void UpdateSearchSuggestions(string query)
        {
            if (searchSuggestionsPopup == null || applyingSearchSuggestion) return;
            query = query.Trim();

            if (string.IsNullOrWhiteSpace(query) || !globalSearchBox.Focused)
            {
                HideSearchSuggestions();
                return;
            }

            string[] terms = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<SearchSuggestion> matches = GetSearchSuggestions()
                .Where(suggestion => terms.All(term =>
                    (suggestion.Title + " " + suggestion.Description + " " + suggestion.Completion +
                        " " + suggestion.Keywords).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderByDescending(suggestion => suggestion.Completion.StartsWith(query,
                    StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(suggestion => suggestion.Title.StartsWith(query,
                    StringComparison.OrdinalIgnoreCase))
                .Take(7)
                .ToList();

            if (matches.Count == 0)
            {
                HideSearchSuggestions();
                return;
            }

            visibleSearchSuggestions.Clear();
            visibleSearchSuggestions.AddRange(matches);
            selectedSearchSuggestion = 0;

            searchSuggestionsPopup.SuspendLayout();
            try
            {
                Control[] previousRows = searchSuggestionsPopup.Controls.Cast<Control>().ToArray();
                searchSuggestionsPopup.Controls.Clear();
                foreach (Control previousRow in previousRows) previousRow.Dispose();

                for (int index = matches.Count - 1; index >= 0; index--)
                    searchSuggestionsPopup.Controls.Add(CreateSearchSuggestionRow(matches[index], index));

                searchSuggestionsPopup.Height = matches.Count * 52 + searchSuggestionsPopup.Padding.Vertical;
                HighlightSearchSuggestion(0);
                searchSuggestionsPopup.BringToFront();
                searchSuggestionsPopup.Visible = true;
            }
            finally
            {
                searchSuggestionsPopup.ResumeLayout(true);
            }
        }

        private IEnumerable<SearchSuggestion> GetSearchSuggestions()
        {
            List<SearchSuggestion> suggestions = new List<SearchSuggestion>
            {
                CreateSearchSuggestion("⌂", "Overview", "System performance summary", "Overview",
                    "overview", "dashboard system health", Render.Blue),
                CreateSearchSuggestion("▦", "Processor", "CPU utilization and logical core activity",
                    "Processor", "processor", "cpu cores processor utilization performance", Render.Blue),
                CreateSearchSuggestion("▤", "Memory", "RAM usage, capacity, and installed modules",
                    "Memory", "memory", "ram memory dimm channels modules available", Render.Purple),
                CreateSearchSuggestion("◷", "Clock speeds", "Processor frequency and reference clocks",
                    "Clock speeds", "clock", "cpu frequency ghz speed clock", Render.Orange),
                CreateSearchSuggestion("▣", "Storage", "Disk activity and available drive capacity",
                    "Storage", "storage", "disk drive ssd hdd files capacity", Render.Green),
                CreateSearchSuggestion("⇅", "Network", "Download, upload, and network throughput",
                    "Network", "network", "internet ethernet wifi download upload speed adapter", Render.Blue),
                CreateSearchSuggestion("☰", "Task manager", "Running applications and process usage",
                    "Task manager", "tasks", "tasks processes apps applications kill", Render.Orange),
                CreateSearchSuggestion("☷", "Hardware details", "Processor, memory, and system hardware",
                    "Hardware details", "hardware", "computer device motherboard components", Render.Purple),
                CreateSearchSuggestion("ⓘ", "Attributions", "about:attributions  •  Third-party artwork credits",
                    "about:attributions", "attributions", "about attribution license credits flaticon icon",
                    Render.Blue)
            };

            foreach (MetricRow row in metricRows)
            {
                if (suggestions.Any(suggestion => string.Equals(suggestion.Title, row.Title,
                    StringComparison.OrdinalIgnoreCase))) continue;

                suggestions.Add(CreateSearchSuggestion("⌕", row.Title, row.Description, row.Title,
                    FindMetricSection(row.Title), row.Description, Render.Blue));
            }

            return suggestions;
        }

        private static SearchSuggestion CreateSearchSuggestion(string symbol, string title,
            string description, string completion, string section, string keywords, Color accent)
        {
            return new SearchSuggestion
            {
                Symbol = symbol,
                Title = title,
                Description = description,
                Completion = completion,
                Section = section,
                Keywords = keywords,
                Accent = accent
            };
        }

        private string FindMetricSection(string title)
        {
            if (title.IndexOf("memory", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("RAM", StringComparison.OrdinalIgnoreCase) >= 0) return "memory";
            if (title.IndexOf("clock", StringComparison.OrdinalIgnoreCase) >= 0) return "clock";
            if (title.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("download", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("upload", StringComparison.OrdinalIgnoreCase) >= 0) return "network";
            if (title.IndexOf("disk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("drive", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("storage", StringComparison.OrdinalIgnoreCase) >= 0) return "storage";
            if (title.IndexOf("processor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("CPU", StringComparison.OrdinalIgnoreCase) >= 0) return "processor";
            if (title.IndexOf("speed", StringComparison.OrdinalIgnoreCase) >= 0) return "clock";
            return currentSection;
        }

        private Panel CreateSearchSuggestionRow(SearchSuggestion suggestion, int index)
        {
            Panel row = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(5, 5, 7, 4),
                Cursor = Cursors.Hand,
                BackColor = Render.Card,
                Tag = index
            };

            Label symbol = CreateLabel(suggestion.Symbol, 13f, suggestion.Accent);
            symbol.Dock = DockStyle.Left;
            symbol.Width = 34;
            symbol.TextAlign = ContentAlignment.MiddleCenter;

            Panel text = new Panel { Dock = DockStyle.Fill, BackColor = Render.Card };
            Label title = CreateLabel(suggestion.Title, 9.2f, Render.Text, true);
            title.Dock = DockStyle.Top;
            title.Height = 21;
            title.TextAlign = ContentAlignment.MiddleLeft;

            Label description = CreateLabel(suggestion.Description, 7.9f, Render.Muted);
            description.Dock = DockStyle.Fill;
            description.TextAlign = ContentAlignment.TopLeft;

            text.Controls.Add(description);
            text.Controls.Add(title);
            row.Controls.Add(text);
            row.Controls.Add(symbol);
            BindSearchSuggestionEvents(row, index);
            return row;
        }

        private void BindSearchSuggestionEvents(Control control, int index)
        {
            control.Cursor = Cursors.Hand;
            control.MouseEnter += delegate { HighlightSearchSuggestion(index); };
            control.Click += delegate { ApplySearchSuggestion(index); };

            foreach (Control child in control.Controls)
                BindSearchSuggestionEvents(child, index);
        }

        private void HighlightSearchSuggestion(int index)
        {
            if (index < 0 || index >= visibleSearchSuggestions.Count) return;
            selectedSearchSuggestion = index;

            foreach (Control row in searchSuggestionsPopup.Controls)
            {
                Color background = Convert.ToInt32(row.Tag) == index ? Render.CardHover : Render.Card;
                SetSearchSuggestionBackground(row, background);
            }
        }

        private static void SetSearchSuggestionBackground(Control control, Color background)
        {
            control.BackColor = background;
            foreach (Control child in control.Controls)
                SetSearchSuggestionBackground(child, background);
        }

        private void HandleSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                HideSearchSuggestions();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (searchSuggestionsPopup != null && searchSuggestionsPopup.Visible &&
                (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up))
            {
                int direction = e.KeyCode == Keys.Down ? 1 : -1;
                int next = (selectedSearchSuggestion + direction + visibleSearchSuggestions.Count) %
                    visibleSearchSuggestions.Count;
                HighlightSearchSuggestion(next);
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (e.KeyCode != Keys.Enter || pageChangeInProgress) return;
            if (searchSuggestionsPopup != null && searchSuggestionsPopup.Visible &&
                selectedSearchSuggestion >= 0)
            {
                ApplySearchSuggestion(selectedSearchSuggestion);
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (!string.Equals(globalSearchBox.Text.Trim(), "about:attributions",
                StringComparison.OrdinalIgnoreCase)) return;

            e.Handled = true;
            e.SuppressKeyPress = true;
            SelectNavigation("attributions");
            ShowPage("attributions");
        }

        private void ApplySearchSuggestion(int index)
        {
            if (pageChangeInProgress || index < 0 || index >= visibleSearchSuggestions.Count) return;
            SearchSuggestion suggestion = visibleSearchSuggestions[index];

            applyingSearchSuggestion = true;
            try
            {
                globalSearchBox.Text = suggestion.Completion;
                globalSearchBox.ForeColor = Render.Text;
                globalSearchBox.SelectionStart = globalSearchBox.Text.Length;
            }
            finally
            {
                applyingSearchSuggestion = false;
            }

            HideSearchSuggestions();
            SelectNavigation(suggestion.Section);
            ShowPage(suggestion.Section);
        }

        private void HideSearchSuggestions()
        {
            if (searchSuggestionsPopup == null) return;
            searchSuggestionsPopup.Visible = false;
            visibleSearchSuggestions.Clear();
            selectedSearchSuggestion = -1;
        }
    }
}
