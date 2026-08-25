using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class CoreUsageGrid : Control
    {
        private float[] values = new float[0];

        internal CoreUsageGrid()
        {
            DoubleBuffered = true;
            BackColor = Render.Card;
            MinimumSize = new Size(100, 88);
        }

        internal void SetValues(float[] samples)
        {
            values = samples ?? new float[0];
            int columns = Math.Max(1, Math.Min(4, Width / 170));
            Height = Math.Max(1, (values.Length + columns - 1) / columns) * 43 + 8;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (values != null && values.Length > 0)
            {
                int columns = Math.Max(1, Math.Min(4, Width / 170));
                Height = ((values.Length + columns - 1) / columns) * 43 + 8;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            int columns = Math.Max(1, Math.Min(4, Width / 170));
            int columnWidth = Width / columns;
            for (int index = 0; index < values.Length; index++)
            {
                int x = index % columns * columnWidth;
                int y = index / columns * 43;
                Rectangle label = new Rectangle(x, y, columnWidth - 14, 19);
                TextRenderer.DrawText(e.Graphics, string.Format("CPU {0}                 {1:0}%", index, values[index]),
                    Font, label, Render.Text, TextFormatFlags.EndEllipsis);
                Rectangle track = new Rectangle(x, y + 24, columnWidth - 20, 5);
                using (SolidBrush background = new SolidBrush(Render.Border))
                using (SolidBrush progress = new SolidBrush(Render.Blue))
                {
                    e.Graphics.FillRectangle(background, track);
                    e.Graphics.FillRectangle(progress, track.X, track.Y,
                        (int)(track.Width * Math.Min(values[index], 100f) / 100f), track.Height);
                }
            }
        }
    }
}
