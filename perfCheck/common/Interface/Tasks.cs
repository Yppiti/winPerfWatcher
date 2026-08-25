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
        private sealed class TaskGridEntry
        {
            internal string Key;
            internal TaskGroupInfo Group;
            internal RunningTaskInfo Process;
            internal bool IsChild;
        }

        private void PopulateTasksPage()
        {
            AddDashboardControl(CreatePageHeading("Task manager",
                "Review running processes, track resource usage, and safely end unprotected tasks"), 0, 12);

            Panel summaryPanel = new Panel { Height = 58 };
            Label summaryHeading = CreateLabel("RUNNING PROCESSES", 8.2f, Render.Blue, true);
            summaryHeading.Dock = DockStyle.Top;
            summaryHeading.Height = 21;
            taskSummary = CreateLabel("Collecting the current process list…", 9.2f, Render.Muted);
            taskSummary.Dock = DockStyle.Top;
            taskSummary.Height = 26;
            summaryPanel.Controls.Add(taskSummary);
            summaryPanel.Controls.Add(summaryHeading);
            AddDashboardControl(summaryPanel, 0, 11);

            RoundedPanel taskCard = new RoundedPanel
            {
                Height = 535,
                Padding = new Padding(14, 12, 14, 11)
            };

            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = 43 };
            RoundedPanel filterContainer = new RoundedPanel
            {
                Dock = DockStyle.Left,
                Width = 290,
                Height = 34,
                Padding = new Padding(9, 7, 9, 4),
                BackColor = Render.Window
            };
            taskSearchBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = Render.Window,
                ForeColor = Render.Muted,
                Font = new Font("Segoe UI", 9f),
                Text = "Filter tasks by name or PID"
            };
            taskSearchBox.GotFocus += delegate
            {
                if (taskSearchBox.Text == "Filter tasks by name or PID")
                {
                    taskSearchBox.Clear();
                    taskSearchBox.ForeColor = Render.Text;
                }
            };
            taskSearchBox.LostFocus += delegate
            {
                if (string.IsNullOrWhiteSpace(taskSearchBox.Text))
                {
                    taskSearchBox.Text = "Filter tasks by name or PID";
                    taskSearchBox.ForeColor = Render.Muted;
                }
            };
            taskSearchBox.TextChanged += delegate { ApplyTaskFilter(); };
            filterContainer.Controls.Add(taskSearchBox);

            refreshTasksButton = CreateTaskActionButton("Refresh", Render.CardHover,
                Render.Text, 95);
            refreshTasksButton.Dock = DockStyle.Right;
            refreshTasksButton.Click += delegate { RefreshTaskListAsync(); };
            toolbar.Controls.Add(filterContainer);
            toolbar.Controls.Add(refreshTasksButton);

            Panel actions = new Panel { Dock = DockStyle.Bottom, Height = 58, Padding = new Padding(0, 11, 0, 0) };
            endTaskButton = CreateTaskActionButton("End task", Render.Red,
                Color.FromArgb(30, 20, 22), 105);
            endTaskButton.Dock = DockStyle.Right;
            endTaskButton.Enabled = false;
            endTaskButton.Click += delegate { EndSelectedTask(); };
            taskSelectionStatus = CreateLabel("Select a task to inspect or end it.", 8.4f, Render.Muted);
            taskSelectionStatus.Dock = DockStyle.Fill;
            taskSelectionStatus.TextAlign = ContentAlignment.MiddleLeft;
            actions.Controls.Add(taskSelectionStatus);
            actions.Controls.Add(endTaskButton);

            taskGrid = CreateTaskGrid();
            taskCard.Controls.Add(taskGrid);
            taskCard.Controls.Add(actions);
            taskCard.Controls.Add(toolbar);
            AddDashboardControl(taskCard, 0, 12);

            Label safetyNote = CreateLabel(
                "Some processes may be marked by the OS or the application itself as 'protected' which prevent it from being terminated.",
                8.5f, Render.Muted);
            safetyNote.Height = 37;
            safetyNote.TextAlign = ContentAlignment.MiddleLeft;
            AddDashboardControl(safetyNote, 0, 4);
            AddFooter();
        }

        private DataGridView CreateTaskGrid()
        {
            DataGridView grid = new TaskDataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Render.Card,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeight = 37,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false,
                GridColor = Render.Border,
                MultiSelect = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                RowTemplate = { Height = 37 },
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Render.Card,
                ForeColor = Render.Muted,
                Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
                SelectionBackColor = Render.Card,
                SelectionForeColor = Render.Muted,
                Padding = new Padding(5, 0, 0, 0)
            };
            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Render.Card,
                ForeColor = Render.Text,
                Font = new Font("Segoe UI", 8.7f),
                SelectionBackColor = Color.FromArgb(48, 72, 91),
                SelectionForeColor = Render.Text,
                Padding = new Padding(5, 0, 0, 0)
            };

            AddTaskColumn(grid, "Process", 235f, 165);
            AddTaskColumn(grid, "PID", 65f, 55);
            AddTaskColumn(grid, "CPU", 75f, 60);
            AddTaskColumn(grid, "Memory", 100f, 78);
            AddTaskColumn(grid, "Threads", 76f, 65);
            AddTaskColumn(grid, "Status", 140f, 100);
            grid.Columns["CPU"].HeaderCell.SortGlyphDirection = SortOrder.Descending;
            grid.SelectionChanged += delegate { if (!taskGridUpdating) UpdateTaskSelection(); };
            grid.CellPainting += PaintTaskProcessCell;
            grid.CellMouseClick += ToggleTaskGroupFromClick;
            grid.ColumnHeaderMouseClick += ChangeTaskSorting;
            grid.KeyDown += ToggleTaskGroupFromKeyboard;
            return grid;
        }

        private static void AddTaskColumn(DataGridView grid, string title, float fillWeight, int minimumWidth)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                HeaderText = title,
                Name = title,
                FillWeight = fillWeight,
                MinimumWidth = minimumWidth,
                SortMode = DataGridViewColumnSortMode.Programmatic
            };
            grid.Columns.Add(column);
        }

        private static Button CreateTaskActionButton(string text, Color background, Color foreground, int width)
        {
            Button button = new Button
            {
                Width = width,
                Height = 35,
                Text = text,
                BackColor = background,
                ForeColor = foreground,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private async void RefreshTaskListAsync()
        {
            await RefreshTaskListCoreAsync();
        }

        private async Task RefreshTaskListCoreAsync()
        {
            if (currentSection != "tasks" || taskGrid == null || taskRefreshInProgress) return;

            // Navigation can replace the grid while the background process scan is running.
            DataGridView destination = taskGrid;
            taskRefreshInProgress = true;
            if (refreshTasksButton != null) refreshTasksButton.Enabled = false;

            try
            {
                bool needsProcessorBaseline = latestTasks.Count == 0;
                List<RunningTaskInfo> processes = await Task.Run(() => CaptureTasksWithIcons());
                if (IsDisposed || Disposing || currentSection != "tasks" || taskGrid != destination) return;

                if (needsProcessorBaseline)
                {
                    // CPU percentages need two samples; do not sort the first page using a column of zeroes.
                    await Task.Delay(350);
                    if (IsDisposed || Disposing || currentSection != "tasks" || taskGrid != destination) return;
                    processes = await Task.Run(() => CaptureTasksWithIcons());
                    if (IsDisposed || Disposing || currentSection != "tasks" || taskGrid != destination) return;
                }

                latestTasks.Clear();
                latestTasks.AddRange(processes);
                ApplyTaskFilter();
            }
            catch (Exception exception)
            {
                if (!IsDisposed && taskSummary != null)
                    taskSummary.Text = "The running task list could not be updated: " + exception.Message;
            }
            finally
            {
                taskRefreshInProgress = false;
                if (!IsDisposed && currentSection == "tasks" && refreshTasksButton != null)
                    refreshTasksButton.Enabled = true;
            }
        }

        private List<RunningTaskInfo> CaptureTasksWithIcons()
        {
            List<RunningTaskInfo> processes = taskProcessMonitor.Capture();
            taskIconCache.Prepare(processes);
            return processes;
        }

        private void ApplyTaskFilter()
        {
            ApplyTaskFilter(false);
        }

        private void ApplyTaskFilter(bool reorderGroups)
        {
            if (taskGrid == null || taskGrid.IsDisposed) return;

            string filter = taskSearchBox == null || taskSearchBox.Text == "Filter tasks by name or PID"
                ? string.Empty : taskSearchBox.Text.Trim();
            List<TaskGroupInfo> groups = latestTasks.GroupBy(task => task.Name,
                StringComparer.OrdinalIgnoreCase)
                .Select(group => new TaskGroupInfo
                {
                    Name = group.Key,
                    // Child rows stay in PID order so a changing CPU sample cannot shuffle an open group.
                    Processes = group.OrderBy(task => task.ProcessId).ToList()
                }).ToList();
            UpdateTaskGroupOrder(groups, reorderGroups);

            Dictionary<string, TaskGroupInfo> groupsByName = groups.ToDictionary(group => group.Name,
                StringComparer.OrdinalIgnoreCase);
            List<TaskGridEntry> visibleRows = new List<TaskGridEntry>();
            int visibleProcessCount = 0;

            foreach (string groupName in taskGroupOrder)
            {
                TaskGroupInfo group;
                if (!groupsByName.TryGetValue(groupName, out group)) continue;

                List<RunningTaskInfo> matchingProcesses = group.Processes
                    .Where(process => MatchesTaskFilter(process, filter)).ToList();
                if (matchingProcesses.Count == 0) continue;
                visibleProcessCount += matchingProcesses.Count;

                if (group.Processes.Count == 1)
                {
                    visibleRows.Add(CreateProcessEntry(group, group.Processes[0], false));
                    continue;
                }

                visibleRows.Add(new TaskGridEntry { Key = "group:" + group.Name, Group = group });
                if (!expandedTaskGroups.Contains(group.Name) && string.IsNullOrWhiteSpace(filter)) continue;

                foreach (RunningTaskInfo process in matchingProcesses)
                    visibleRows.Add(CreateProcessEntry(group, process, true));
            }

            UpdateTaskRows(visibleRows);

            if (taskSummary != null)
            {
                int protectedCount = latestTasks.Count(task => task.IsProtected);
                taskSummary.Text = string.Format("{0} applications  •  {1} processes  •  {2} protected  •  Showing {3}",
                    groups.Count, latestTasks.Count, protectedCount, visibleProcessCount);
            }

            UpdateTaskSelection();
        }

        private static TaskGridEntry CreateProcessEntry(TaskGroupInfo group, RunningTaskInfo process, bool isChild)
        {
            return new TaskGridEntry
            {
                Key = "process:" + process.ProcessId + ":" + process.StartTimeUtc.Ticks,
                Group = group,
                Process = process,
                IsChild = isChild
            };
        }

        private static bool MatchesTaskFilter(RunningTaskInfo process, string filter)
        {
            return string.IsNullOrWhiteSpace(filter) ||
                process.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                process.ProcessId.ToString().IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (!string.IsNullOrWhiteSpace(process.WindowTitle) &&
                    process.WindowTitle.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private void UpdateTaskGroupOrder(List<TaskGroupInfo> groups, bool reorderGroups)
        {
            HashSet<string> activeGroups = new HashSet<string>(groups.Select(group => group.Name),
                StringComparer.OrdinalIgnoreCase);
            taskGroupOrder.RemoveAll(groupName => !activeGroups.Contains(groupName));
            expandedTaskGroups.RemoveWhere(groupName => !activeGroups.Contains(groupName));

            if (reorderGroups || taskGroupOrder.Count == 0)
            {
                taskGroupOrder.Clear();
                taskGroupOrder.AddRange(SortTaskGroups(groups).Select(group => group.Name));
                return;
            }

            HashSet<string> knownGroups = new HashSet<string>(taskGroupOrder, StringComparer.OrdinalIgnoreCase);
            IEnumerable<TaskGroupInfo> newGroups = groups.Where(group => !knownGroups.Contains(group.Name));

            // Keep existing applications in place while live counters change underneath them.
            taskGroupOrder.AddRange(SortTaskGroups(newGroups).Select(group => group.Name));
        }

        private IEnumerable<TaskGroupInfo> SortTaskGroups(IEnumerable<TaskGroupInfo> groups)
        {
            Func<TaskGroupInfo, IComparable> sortValue;
            switch (taskSortColumn)
            {
                case "Process": sortValue = group => group.Name; break;
                case "PID": sortValue = group => group.PrimaryProcess.ProcessId; break;
                case "Memory": sortValue = group => group.MemoryBytes; break;
                case "Threads": sortValue = group => group.ThreadCount; break;
                case "Status": sortValue = group => group.Processes.Any(process => process.IsProtected); break;
                default: sortValue = group => group.CpuUsage; break;
            }

            IOrderedEnumerable<TaskGroupInfo> ordered = taskSortDescending
                ? groups.OrderByDescending(sortValue)
                : groups.OrderBy(sortValue);
            return ordered.ThenByDescending(group => group.MemoryBytes)
                .ThenBy(group => group.Name, StringComparer.OrdinalIgnoreCase);
        }

        private void UpdateTaskRows(List<TaskGridEntry> entries)
        {
            string selectedKey = taskGrid.SelectedRows.Count == 0 ? null
                : GetTaskEntryKey(taskGrid.SelectedRows[0]);
            string topRowKey = null;
            if (taskGrid.FirstDisplayedScrollingRowIndex >= 0)
                topRowKey = GetTaskEntryKey(taskGrid.Rows[taskGrid.FirstDisplayedScrollingRowIndex]);

            bool structureChanged = false;
            taskGridUpdating = true;
            taskGrid.SuspendLayout();
            try
            {
                for (int index = 0; index < entries.Count; index++)
                {
                    TaskGridEntry entry = entries[index];
                    DataGridViewRow row = index < taskGrid.Rows.Count ? taskGrid.Rows[index] : null;

                    if (row == null || !string.Equals(GetTaskEntryKey(row), entry.Key,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        int existingIndex = FindTaskRowIndex(entry.Key, index + 1);
                        if (existingIndex >= 0)
                        {
                            row = taskGrid.Rows[existingIndex];
                            taskGrid.Rows.RemoveAt(existingIndex);
                            taskGrid.Rows.Insert(index, row);
                        }
                        else
                        {
                            taskGrid.Rows.Insert(index, string.Empty, string.Empty, string.Empty,
                                string.Empty, string.Empty, string.Empty);
                            row = taskGrid.Rows[index];
                        }

                        structureChanged = true;
                    }

                    UpdateTaskRow(row, entry);
                }

                while (taskGrid.Rows.Count > entries.Count)
                {
                    taskGrid.Rows.RemoveAt(taskGrid.Rows.Count - 1);
                    structureChanged = true;
                }

                RestoreTaskGridPosition(selectedKey, topRowKey, structureChanged);
            }
            finally
            {
                taskGrid.ResumeLayout(true);
                taskGridUpdating = false;
            }
        }

        private int FindTaskRowIndex(string key, int startIndex)
        {
            for (int index = startIndex; index < taskGrid.Rows.Count; index++)
                if (string.Equals(GetTaskEntryKey(taskGrid.Rows[index]), key,
                    StringComparison.OrdinalIgnoreCase)) return index;
            return -1;
        }

        private static string GetTaskEntryKey(DataGridViewRow row)
        {
            TaskGridEntry entry = row == null ? null : row.Tag as TaskGridEntry;
            return entry == null ? null : entry.Key;
        }

        private void UpdateTaskRow(DataGridViewRow row, TaskGridEntry entry)
        {
            bool isGroup = entry.Process == null;
            RunningTaskInfo process = entry.Process;
            TaskGroupInfo group = entry.Group;
            int protectedCount = group.Processes.Count(item => item.IsProtected);
            string status = isGroup
                ? protectedCount == 0 ? "Running"
                    : protectedCount == group.Processes.Count ? "Protected" : "Mixed"
                : process.IsProtected ? "Protected" : "Running";

            row.Tag = entry;
            SetTaskCellValue(row.Cells[0], isGroup
                ? string.Format("{0} ({1})", group.Name, group.Processes.Count)
                : process.Name);
            SetTaskCellValue(row.Cells[1], isGroup ? "—" : process.ProcessId.ToString());
            SetTaskCellValue(row.Cells[2], string.Format("{0:0.0}%",
                isGroup ? group.CpuUsage : process.CpuUsage));
            SetTaskCellValue(row.Cells[3], UnitFormatter.FormatBytes(
                isGroup ? group.MemoryBytes : process.MemoryBytes));
            SetTaskCellValue(row.Cells[4], (isGroup ? group.ThreadCount : process.ThreadCount).ToString());
            SetTaskCellValue(row.Cells[5], status);

            row.Cells[5].Style.ForeColor = status == "Running" ? Render.Green : Render.Orange;
            row.Cells[5].ToolTipText = isGroup
                ? protectedCount == 0 ? "All processes in this application can be ended."
                    : string.Format("{0} protected process{1} cannot be ended.", protectedCount,
                        protectedCount == 1 ? string.Empty : "es")
                : process.IsProtected ? process.ProtectionReason : "This task can be ended.";
            row.Cells[0].ToolTipText = isGroup
                ? "Click to expand or collapse this application."
                : string.IsNullOrWhiteSpace(process.WindowTitle) ? process.Name : process.WindowTitle;
        }

        private static void SetTaskCellValue(DataGridViewCell cell, string value)
        {
            if (!string.Equals(Convert.ToString(cell.Value), value, StringComparison.Ordinal))
                cell.Value = value;
        }

        private void RestoreTaskGridPosition(string selectedKey, string topRowKey, bool structureChanged)
        {
            if (string.IsNullOrWhiteSpace(selectedKey))
            {
                taskGrid.ClearSelection();
            }
            else
            {
                int selectedIndex = FindTaskRowIndex(selectedKey, 0);
                if (selectedIndex >= 0 && !taskGrid.Rows[selectedIndex].Selected)
                {
                    taskGrid.ClearSelection();
                    taskGrid.Rows[selectedIndex].Selected = true;
                }
                else if (selectedIndex < 0)
                {
                    taskGrid.ClearSelection();
                }
            }

            if (!structureChanged || string.IsNullOrWhiteSpace(topRowKey)) return;

            int topIndex = FindTaskRowIndex(topRowKey, 0);
            if (topIndex >= 0 && taskGrid.Rows[topIndex].Visible)
            {
                try { taskGrid.FirstDisplayedScrollingRowIndex = topIndex; }
                catch (InvalidOperationException) { }
                catch (ArgumentOutOfRangeException) { }
            }
        }

        private void PaintTaskProcessCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0) return;

            TaskGridEntry entry = taskGrid.Rows[e.RowIndex].Tag as TaskGridEntry;
            if (entry == null) return;

            e.PaintBackground(e.CellBounds, true);
            bool isGroup = entry.Process == null;
            int indent = entry.IsChild ? 18 : 0;
            int iconX = e.CellBounds.Left + 25 + indent;
            int centerY = e.CellBounds.Top + (e.CellBounds.Height - 17) / 2;

            if (isGroup)
            {
                string disclosure = expandedTaskGroups.Contains(entry.Group.Name) ? "⌄" : "›";
                TextRenderer.DrawText(e.Graphics, disclosure, e.CellStyle.Font,
                    new Rectangle(e.CellBounds.Left + 6, e.CellBounds.Top, 18, e.CellBounds.Height),
                    Render.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.NoPadding);
            }

            RunningTaskInfo iconSource = isGroup ? entry.Group.PrimaryProcess : entry.Process;
            Image applicationIcon = taskIconCache.Get(iconSource);
            if (applicationIcon != null)
                e.Graphics.DrawImage(applicationIcon, new Rectangle(iconX, centerY, 17, 17));

            int textX = iconX + 24;
            Rectangle textBounds = new Rectangle(textX, e.CellBounds.Top,
                Math.Max(0, e.CellBounds.Right - textX - 5), e.CellBounds.Height);
            Color textColor = (e.State & DataGridViewElementStates.Selected) != 0
                ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
            TextRenderer.DrawText(e.Graphics, Convert.ToString(e.FormattedValue), e.CellStyle.Font,
                textBounds, textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            e.Handled = true;
        }

        private void ToggleTaskGroupFromClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0 || e.Button != MouseButtons.Left) return;
            ToggleTaskGroup(taskGrid.Rows[e.RowIndex].Tag as TaskGridEntry);
        }

        private void ToggleTaskGroupFromKeyboard(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Space && e.KeyCode != Keys.Enter) return;
            if (taskGrid.SelectedRows.Count == 0) return;

            TaskGridEntry entry = taskGrid.SelectedRows[0].Tag as TaskGridEntry;
            if (entry == null || entry.Process != null) return;
            ToggleTaskGroup(entry);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void ToggleTaskGroup(TaskGridEntry entry)
        {
            if (entry == null || entry.Process != null) return;

            if (!expandedTaskGroups.Add(entry.Group.Name))
                expandedTaskGroups.Remove(entry.Group.Name);
            ApplyTaskFilter();
        }

        private void ChangeTaskSorting(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.ColumnIndex < 0) return;

            string column = taskGrid.Columns[e.ColumnIndex].Name;
            if (column == taskSortColumn)
                taskSortDescending = !taskSortDescending;
            else
            {
                taskSortColumn = column;
                taskSortDescending = column == "CPU" || column == "Memory" || column == "Threads";
            }

            foreach (DataGridViewColumn gridColumn in taskGrid.Columns)
                gridColumn.HeaderCell.SortGlyphDirection = gridColumn.Name == taskSortColumn
                    ? taskSortDescending ? SortOrder.Descending : SortOrder.Ascending
                    : SortOrder.None;

            ApplyTaskFilter(true);
        }

        private void UpdateTaskSelection()
        {
            if (taskGrid == null || taskSelectionStatus == null || endTaskButton == null) return;

            if (taskGrid.SelectedRows.Count == 0)
            {
                taskSelectionStatus.Text = "Select a task to inspect or end it.";
                taskSelectionStatus.ForeColor = Render.Muted;
                endTaskButton.Enabled = false;
                return;
            }

            TaskGridEntry entry = taskGrid.SelectedRows[0].Tag as TaskGridEntry;
            if (entry == null)
            {
                endTaskButton.Enabled = false;
                return;
            }

            if (entry.Process == null)
            {
                int protectedCount = entry.Group.Processes.Count(process => process.IsProtected);
                if (protectedCount > 0)
                {
                    taskSelectionStatus.Text = string.Format(
                        "{0} includes {1} protected process{2}. Expand it to select an individual task.",
                        entry.Group.Name, protectedCount, protectedCount == 1 ? string.Empty : "es");
                    taskSelectionStatus.ForeColor = Render.Orange;
                    endTaskButton.Enabled = false;
                }
                else
                {
                    taskSelectionStatus.Text = string.Format("Selected {0}  •  {1} processes  •  {2}",
                        entry.Group.Name, entry.Group.Processes.Count,
                        UnitFormatter.FormatBytes(entry.Group.MemoryBytes));
                    taskSelectionStatus.ForeColor = Render.Text;
                    endTaskButton.Enabled = true;
                }

                return;
            }

            RunningTaskInfo task = entry.Process;
            if (task.IsProtected)
            {
                taskSelectionStatus.Text = task.Name + " is protected: " + task.ProtectionReason;
                taskSelectionStatus.ForeColor = Render.Orange;
                endTaskButton.Enabled = false;
            }
            else
            {
                taskSelectionStatus.Text = string.Format("Selected {0}  •  PID {1}  •  {2}",
                    task.Name, task.ProcessId, UnitFormatter.FormatBytes(task.MemoryBytes));
                taskSelectionStatus.ForeColor = Render.Text;
                endTaskButton.Enabled = true;
            }
        }

        private void EndSelectedTask()
        {
            if (taskGrid == null || taskGrid.SelectedRows.Count == 0) return;

            TaskGridEntry entry = taskGrid.SelectedRows[0].Tag as TaskGridEntry;
            if (entry == null) return;

            if (entry.Process == null)
            {
                EndSelectedTaskGroup(entry.Group);
                return;
            }

            RunningTaskInfo task = entry.Process;

            if (task.IsProtected)
            {
                MessageBox.Show(this, "This process is protected and cannot be ended." + Environment.NewLine +
                    task.ProtectionReason, "Protected process", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Default to No so an accidental Enter key cannot terminate a process.
            DialogResult confirmation = MessageBox.Show(this,
                string.Format("Are you sure you want to end {0} (PID {1})?{2}{2}" +
                    "Any unsaved work associated with this process may be lost.",
                    task.Name, task.ProcessId, Environment.NewLine),
                "Confirm end task", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (confirmation != DialogResult.Yes) return;

            string message;
            bool ended = taskProcessMonitor.TryTerminate(task, out message);
            if (taskSelectionStatus != null)
            {
                taskSelectionStatus.Text = message;
                taskSelectionStatus.ForeColor = ended ? Render.Green : Render.Orange;
            }

            if (!ended)
                MessageBox.Show(this, message, "Task could not be ended", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            RefreshTaskListAsync();
        }

        private void EndSelectedTaskGroup(TaskGroupInfo group)
        {
            if (group.Processes.Any(process => process.IsProtected))
            {
                MessageBox.Show(this,
                    "This application contains protected processes. Expand the group and select an unprotected task instead.",
                    "Protected process", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirmation = MessageBox.Show(this,
                string.Format("Are you sure you want to end {0} and all {1} associated processes?{2}{2}" +
                    "Any unsaved work associated with this application may be lost.",
                    group.Name, group.Processes.Count, Environment.NewLine),
                "Confirm end application", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (confirmation != DialogResult.Yes) return;

            int endedCount = 0;
            string failure = null;
            foreach (RunningTaskInfo process in group.Processes)
            {
                string message;
                if (taskProcessMonitor.TryTerminate(process, out message))
                    endedCount++;
                else
                    failure = message;
            }

            if (taskSelectionStatus != null)
            {
                taskSelectionStatus.Text = failure == null
                    ? string.Format("Ended {0} process{1} for {2}.", endedCount,
                        endedCount == 1 ? string.Empty : "es", group.Name)
                    : string.Format("Ended {0} process{1}. {2}", endedCount,
                        endedCount == 1 ? string.Empty : "es", failure);
                taskSelectionStatus.ForeColor = failure == null ? Render.Green : Render.Orange;
            }

            if (endedCount == 0 && failure != null)
                MessageBox.Show(this, failure, "Application could not be ended",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);

            RefreshTaskListAsync();
        }

    }
}
