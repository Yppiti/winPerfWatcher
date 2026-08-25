using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class NavigationItem : Control
    {
        private bool hovered;
        private bool selected;

        internal NavigationItem(string symbol, string title, Color accent)
        {
            Symbol = symbol;
            Text = title;
            Accent = accent;
            Height = 43;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.5f);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        internal string Symbol { get; private set; }
        internal Color Accent { get; private set; }
        internal bool Selected { get { return selected; } set { selected = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (selected || hovered)
            {
                using (GraphicsPath path = Render.RoundedRectangle(new Rectangle(0, 2, Width - 1, Height - 5), 6))
                using (SolidBrush brush = new SolidBrush(selected ? Render.CardHover : Render.Card))
                    e.Graphics.FillPath(brush, path);
            }
            if (selected)
            {
                using (SolidBrush brush = new SolidBrush(Accent)) e.Graphics.FillRectangle(brush, 1, 12, 3, Height - 24);
            }
            using (Font iconFont = new Font("Segoe UI Symbol", 12f))
                TextRenderer.DrawText(e.Graphics, Symbol, iconFont, new Rectangle(13, 0, 30, Height), Accent,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(48, 0, Width - 53, Height), Render.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
