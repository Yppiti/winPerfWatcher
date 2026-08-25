using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class SplashProgressIndicator : Control
    {
        private readonly Timer animationTimer;
        private int position;

        internal SplashProgressIndicator()
        {
            DoubleBuffered = true;
            BackColor = Render.Card;
            animationTimer = new Timer { Interval = 25 };
            animationTimer.Tick += AdvanceAnimation;
            animationTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animationTimer.Stop();
                animationTimer.Tick -= AdvanceAnimation;
                animationTimer.Dispose();
            }

            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 1 || Height < 1) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int barHeight = Math.Max(2, Height - 2);
            using (SolidBrush track = new SolidBrush(Render.Border))
                e.Graphics.FillRectangle(track, 0, 1, Width, barHeight);

            int segmentWidth = Math.Max(55, Width / 4);
            int left = position - segmentWidth;
            using (LinearGradientBrush accent = new LinearGradientBrush(
                new Rectangle(left, 0, segmentWidth, Height),
                Color.FromArgb(35, Render.Blue), Render.Blue, 0f))
                e.Graphics.FillRectangle(accent, left, 1, segmentWidth, barHeight);
        }

        private void AdvanceAnimation(object sender, EventArgs e)
        {
            position += 9;
            if (position > Width + Math.Max(55, Width / 4)) position = 0;
            Invalidate();
        }
    }
}
