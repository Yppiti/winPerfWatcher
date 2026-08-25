using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal static class Render
    {
        internal static readonly Color Window = Color.FromArgb(24, 25, 29);
        internal static readonly Color Sidebar = Color.FromArgb(29, 30, 34);
        internal static readonly Color Card = Color.FromArgb(36, 38, 43);
        internal static readonly Color CardHover = Color.FromArgb(43, 46, 52);
        internal static readonly Color Border = Color.FromArgb(51, 53, 59);
        internal static readonly Color Text = Color.FromArgb(244, 245, 247);
        internal static readonly Color Muted = Color.FromArgb(162, 166, 175);
        internal static readonly Color Blue = Color.FromArgb(96, 190, 255);
        internal static readonly Color Purple = Color.FromArgb(181, 145, 255);
        internal static readonly Color Green = Color.FromArgb(95, 211, 163);
        internal static readonly Color Orange = Color.FromArgb(255, 181, 93);
        internal static readonly Color Red = Color.FromArgb(255, 111, 121);

        internal static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
