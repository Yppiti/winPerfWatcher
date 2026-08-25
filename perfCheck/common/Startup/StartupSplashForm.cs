using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using perfCheck.Common.Graphical;
using perfCheck.Common.Monitoring;

namespace perfCheck.Common.Startup
{
    internal sealed class StartupSplashForm : Form
    {
        internal StartupSplashForm()
        {
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Render.Card;
            ClientSize = new Size(520, 205);
            DoubleBuffered = true;
            Font = new Font("Segoe UI", 9f);
            ForeColor = Render.Text;
            FormBorderStyle = FormBorderStyle.None;
            Padding = new Padding(27, 21, 27, 21);
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Starting Performance Watcher";

            Panel brand = new Panel { Dock = DockStyle.Top, Height = 58 };
            Label icon = new Label
            {
                Dock = DockStyle.Left,
                Width = 53,
                Text = "◉",
                Font = new Font("Segoe UI Symbol", 27f),
                ForeColor = Render.Blue,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Label title = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Performance Watcher",
                Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold),
                ForeColor = Render.Text,
                TextAlign = ContentAlignment.MiddleLeft
            };
            brand.Controls.Add(title);
            brand.Controls.Add(icon);

            Label message = new Label
            {
                Dock = DockStyle.Top,
                Height = 39,
                Text = "Please wait.. Compiling performance metrics...",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Render.Text,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label explanation = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Text = "This process might take a moment while this completes...",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Render.Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            SplashProgressIndicator progress = new SplashProgressIndicator
            {
                Dock = DockStyle.Bottom,
                Height = 8
            };

            Controls.Add(progress);
            Controls.Add(explanation);
            Controls.Add(message);
            Controls.Add(brand);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen border = new Pen(Render.Border))
                e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        }
    }
}
