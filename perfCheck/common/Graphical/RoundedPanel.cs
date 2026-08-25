using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal class RoundedPanel : Panel
    {
        internal RoundedPanel()
        {
            DoubleBuffered = true;
            BackColor = Render.Card;
            Padding = new Padding(18);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 20 || Height < 20) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Render.RoundedRectangle(new Rectangle(0, 0, Width - 1, Height - 1), 8))
            using (Pen border = new Pen(Render.Border)) e.Graphics.DrawPath(border, path);
        }
    }
}
