using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class AccordionDetailsPanel : Panel
    {
        private readonly Color accent;

        internal AccordionDetailsPanel(Color accent)
        {
            this.accent = accent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Render.Window;
            Padding = new Padding(19, 5, 0, 11);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Height < 12) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen connector = new Pen(Color.FromArgb(185, accent), 3f))
            {
                e.Graphics.DrawLine(connector, 6, 0, 6, Height - 12);
                e.Graphics.DrawLine(connector, 6, 21, 16, 21);
            }
        }
    }
}
