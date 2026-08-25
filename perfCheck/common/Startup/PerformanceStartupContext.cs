using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using perfCheck.Common.Graphical;
using perfCheck.Common.Monitoring;

namespace perfCheck.Common.Startup
{
    internal sealed class PerformanceStartupContext : ApplicationContext
    {
        private readonly StartupSplashForm splash;

        internal PerformanceStartupContext()
        {
            splash = new StartupSplashForm();
            // Show something before touching performance counters; their first lookup can be slow.
            MainForm = splash;
            splash.Shown += StartDashboard;
            splash.Show();
        }

        private async void StartDashboard(object sender, EventArgs e)
        {
            splash.Shown -= StartDashboard;
            SystemPerformanceMonitor preparedMonitor = null;

            try
            {
                // Keep counter initialization off the UI thread so the splash can repaint and animate.
                preparedMonitor = await Task.Run(() => new SystemPerformanceMonitor());
                if (splash.IsDisposed)
                {
                    preparedMonitor.Dispose();
                    return;
                }

                mainInterface dashboard = new mainInterface(preparedMonitor);
                preparedMonitor = null;
                // Swap the context's main form before closing the splash or WinForms will exit.
                MainForm = dashboard;
                dashboard.Show();
                splash.Close();
                splash.Dispose();
                dashboard.Activate();
            }
            catch (Exception exception)
            {
                if (preparedMonitor != null) preparedMonitor.Dispose();
                MessageBox.Show(splash,
                    "The performance dashboard could not start." + Environment.NewLine + Environment.NewLine + exception.Message,
                    "Performance Watcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
                splash.Close();
                ExitThread();
            }
        }
    }
}
