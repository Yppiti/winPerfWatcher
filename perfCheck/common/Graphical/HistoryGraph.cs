using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class HistoryGraph : Control
    {
        private readonly List<float> samples = new List<float>();
        private float maximum = 100f;

        internal HistoryGraph(Color accent)
        {
            Accent = accent;
            BackColor = Render.Card;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        internal Color Accent { get; private set; }
        internal bool AutoScaleValues { get; set; }

        internal void AddSample(float value)
        {
            samples.Add(Math.Max(0f, value));
            // The dashboard samples once a second, so 60 points represent one minute.
            if (samples.Count > 60) samples.RemoveAt(0);
            if (AutoScaleValues)
            {
                // Throughput has no fixed ceiling; leave a little headroom above the busiest sample.
                maximum = 1f;
                foreach (float sample in samples) maximum = Math.Max(maximum, sample * 1.2f);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 20 || Height < 20) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle chart = new Rectangle(2, 8, Width - 5, Height - 21);
            using (Pen grid = new Pen(Color.FromArgb(43, Accent)))
            {
                for (int index = 0; index <= 4; index++)
                {
                    float y = chart.Top + chart.Height * index / 4f;
                    e.Graphics.DrawLine(grid, chart.Left, y, chart.Right, y);
                }
                for (int index = 0; index <= 6; index++)
                {
                    float x = chart.Left + chart.Width * index / 6f;
                    e.Graphics.DrawLine(grid, x, chart.Top, x, chart.Bottom);
                }
            }
            if (samples.Count > 1)
            {
                PointF[] points = new PointF[samples.Count];
                for (int index = 0; index < samples.Count; index++)
                    points[index] = new PointF(chart.Right - (samples.Count - 1 - index) * chart.Width / 59f,
                        chart.Bottom - Math.Min(samples[index] / maximum, 1f) * chart.Height);
                using (GraphicsPath fill = new GraphicsPath())
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(37, Accent)))
                using (Pen line = new Pen(Accent, 2.2f))
                {
                    fill.AddLines(points);
                    fill.AddLine(points[points.Length - 1], new PointF(points[points.Length - 1].X, chart.Bottom));
                    fill.AddLine(new PointF(points[0].X, chart.Bottom), points[0]);
                    fill.CloseFigure();
                    e.Graphics.FillPath(brush, fill);
                    e.Graphics.DrawLines(line, points);
                }
            }
            TextRenderer.DrawText(e.Graphics, "60 seconds", Font, new Point(chart.Left, Height - 15), Render.Muted);
            TextRenderer.DrawText(e.Graphics, "Now", Font, new Rectangle(chart.Right - 38, Height - 16, 38, 16),
                Render.Muted, TextFormatFlags.Right);
        }
    }
}
