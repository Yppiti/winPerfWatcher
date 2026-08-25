using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class StatusSparkline : Control
    {
        private readonly List<float> processorSamples = new List<float>();
        private readonly List<float> memorySamples = new List<float>();
        private bool highlightProcessor;
        private bool highlightMemory;
        private Color alertColor = Render.Green;

        internal StatusSparkline()
        {
            BackColor = Render.Card;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        internal void AddSample(float processorUsage, float memoryUsage,
            bool processorElevated, bool memoryElevated, Color severity)
        {
            processorSamples.Add(Math.Max(0f, Math.Min(100f, processorUsage)));
            memorySamples.Add(Math.Max(0f, Math.Min(100f, memoryUsage)));
            if (processorSamples.Count > 45) processorSamples.RemoveAt(0);
            if (memorySamples.Count > 45) memorySamples.RemoveAt(0);

            highlightProcessor = processorElevated;
            highlightMemory = memoryElevated;
            alertColor = severity;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 42 || Height < 18) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle chart = new Rectangle(27, 5, Width - 29, Height - 11);
            using (Pen grid = new Pen(Color.FromArgb(75, Render.Border)))
            {
                e.Graphics.DrawLine(grid, chart.Left, chart.Top, chart.Right, chart.Top);
                e.Graphics.DrawLine(grid, chart.Left, chart.Bottom, chart.Right, chart.Bottom);
                e.Graphics.DrawLine(grid, chart.Left, chart.Top + chart.Height / 2,
                    chart.Right, chart.Top + chart.Height / 2);
            }

            using (Font scaleFont = new Font("Segoe UI", 6.2f))
            {
                TextRenderer.DrawText(e.Graphics, "100%", scaleFont,
                    new Rectangle(0, chart.Top - 4, 26, 12), Render.Muted,
                    TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(e.Graphics, "0%", scaleFont,
                    new Rectangle(0, chart.Bottom - 7, 26, 12), Render.Muted,
                    TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
            }

            // A single warning gets its alert color; two active resources keep separate traces.
            if (highlightProcessor && !highlightMemory)
            {
                DrawTrace(e.Graphics, chart, processorSamples, alertColor, true);
            }
            else if (highlightMemory && !highlightProcessor)
            {
                DrawTrace(e.Graphics, chart, memorySamples, alertColor, true);
            }
            else
            {
                Color cpuColor = highlightProcessor
                    ? Render.Blue : Color.FromArgb(175, Render.Blue);
                Color ramColor = highlightMemory
                    ? Render.Purple : Color.FromArgb(175, Render.Purple);
                DrawTrace(e.Graphics, chart, memorySamples, ramColor, true);
                DrawTrace(e.Graphics, chart, processorSamples, cpuColor, false);
            }
        }

        private static void DrawTrace(Graphics graphics, Rectangle chart, IList<float> samples,
            Color color, bool fillArea)
        {
            if (samples.Count < 2) return;

            PointF[] points = new PointF[samples.Count];
            for (int index = 0; index < samples.Count; index++)
                points[index] = new PointF(
                    chart.Right - (samples.Count - 1 - index) * chart.Width / 44f,
                    chart.Bottom - samples[index] / 100f * chart.Height);

            if (fillArea)
            {
                using (GraphicsPath area = new GraphicsPath())
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(35, color)))
                {
                    area.AddLines(points);
                    area.AddLine(points[points.Length - 1],
                        new PointF(points[points.Length - 1].X, chart.Bottom));
                    area.AddLine(new PointF(points[0].X, chart.Bottom), points[0]);
                    area.CloseFigure();
                    graphics.FillPath(fill, area);
                }
            }

            using (Pen trace = new Pen(color, 1.8f))
                graphics.DrawLines(trace, points);
        }
    }
}
