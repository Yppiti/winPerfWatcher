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
    public partial class mainInterface : Form
    {
        private readonly List<NavigationItem> navigationItems = new List<NavigationItem>();
        private readonly List<MetricRow> metricRows = new List<MetricRow>();
        private readonly Dictionary<MetricRow, Control> overviewDetailSections = new Dictionary<MetricRow, Control>();
        private readonly Timer refreshTimer = new Timer();
        private readonly List<SearchSuggestion> visibleSearchSuggestions = new List<SearchSuggestion>();
        private readonly TaskProcessMonitor taskProcessMonitor = new TaskProcessMonitor();
        private readonly TaskIconCache taskIconCache = new TaskIconCache();
        private readonly List<RunningTaskInfo> latestTasks = new List<RunningTaskInfo>();
        private readonly List<string> taskGroupOrder = new List<string>();
        private readonly HashSet<string> expandedTaskGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private SystemPerformanceMonitor monitor;
        private HardwareDetails hardwareDetails;
        private PerformanceSnapshot latestSnapshot;
        private string currentSection = "overview";
        private Panel scrollArea;
        private Panel contentLoadingOverlay;
        private RoundedPanel searchSuggestionsPopup;
        private TextBox globalSearchBox;
        private TableLayoutPanel dashboard;
        private Label statusTitle;
        private Label statusDetail;
        private Label statusIcon;
        private Label statusLiveBadge;
        private StatusSparkline statusSparkline;
        private Label processorHeading;
        private Label memoryHeading;
        private Label processorDetail;
        private Label memoryDetail;
        private Label clockDetail;
        private Label networkDetail;
        private Label storageHeading;
        private Label storageDetail;
        private Label clockPageDetail;
        private Label hardwareCaption;
        private Label memoryModulesLabel;
        private Label footerLabel;
        private HistoryGraph processorGraph;
        private HistoryGraph memoryGraph;
        private HistoryGraph networkGraph;
        private HistoryGraph storageGraph;
        private CoreUsageGrid coreGrid;
        private MetricRow cpuRow;
        private MetricRow memoryRow;
        private MetricRow clockRow;
        private MetricRow diskRow;
        private MetricRow networkRow;
        private MetricRow downloadRow;
        private MetricRow uploadRow;
        private MetricRow linkRow;
        private MetricRow capacityRow;
        private MetricRow availableMemoryRow;
        private MetricRow moduleCountRow;
        private MetricRow clockReferenceRow;
        private RoundedPanel processorDetailsCard;
        private RoundedPanel memoryDetailsCard;
        private RoundedPanel networkDetailsCard;
        private RoundedPanel clockDetailsCard;
        private RoundedPanel storageDetailsCard;
        private DataGridView taskGrid;
        private Label taskSummary;
        private Label taskSelectionStatus;
        private TextBox taskSearchBox;
        private Button endTaskButton;
        private Button refreshTasksButton;
        private bool pageChangeInProgress;
        private bool applyingSearchSuggestion;
        private bool taskGridUpdating;
        private bool taskRefreshInProgress;
        private int taskRefreshTicks;
        private int selectedSearchSuggestion = -1;
        private string taskSortColumn = "CPU";
        private bool taskSortDescending = true;

        public mainInterface() : this(null)
        {
        }

        internal mainInterface(SystemPerformanceMonitor preparedMonitor)
        {
            // The startup context can hand us counters that were already warmed up on a worker thread.
            monitor = preparedMonitor;
            InitializeComponent();
            DoubleBuffered = true;
            BuildInterface();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                if (monitor == null) monitor = new SystemPerformanceMonitor();
                RefreshMetrics();
                // WinForms timers tick on the UI thread, so control updates do not need Invoke.
                refreshTimer.Interval = 1000;
                refreshTimer.Tick += delegate { RefreshMetrics(); };
                refreshTimer.Start();
                LoadHardwareDetails();
            }
            catch (Exception exception)
            {
                statusTitle.Text = "Monitoring could not start";
                statusDetail.Text = exception.Message;
                statusTitle.ForeColor = Render.Orange;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            refreshTimer.Stop();
            refreshTimer.Dispose();
            taskIconCache.Dispose();
            if (monitor != null) monitor.Dispose();
            base.OnFormClosed(e);
        }
    }
}
