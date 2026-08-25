using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class MetricRow : RoundedPanel
    {
        private bool hovered;
        private readonly Label titleLabel;
        private readonly Label detailLabel;
        private readonly Label valueLabel;
        private readonly Label arrowLabel;
        private readonly Color accent;
        private bool expanded;
        private bool expandable;

        internal MetricRow(string symbol, string title, string detail, Color accent)
        {
            this.accent = accent;
            Height = 78;
            Padding = new Padding(14, 10, 14, 10);
            Cursor = Cursors.Hand;
            Label icon = new Label { Dock = DockStyle.Left, Width = 42, Text = symbol,
                Font = new Font("Segoe UI Symbol", 16f), ForeColor = accent, TextAlign = ContentAlignment.MiddleCenter };
            arrowLabel = new Label { Dock = DockStyle.Right, Width = 24, Text = "›",
                Font = new Font("Segoe UI", 17f), ForeColor = Render.Muted, TextAlign = ContentAlignment.MiddleRight };
            valueLabel = new Label { Dock = DockStyle.Right, Width = 170, ForeColor = accent,
                Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight };
            Panel textPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 7, 0, 3) };
            titleLabel = new Label { Dock = DockStyle.Top, Height = 23, Text = title, ForeColor = Render.Text,
                Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold) };
            detailLabel = new Label { Dock = DockStyle.Fill, Text = detail, ForeColor = Render.Muted,
                Font = new Font("Segoe UI", 8.5f) };
            textPanel.Controls.Add(detailLabel);
            textPanel.Controls.Add(titleLabel);
            Controls.Add(textPanel);
            Controls.Add(valueLabel);
            Controls.Add(arrowLabel);
            Controls.Add(icon);
            WireChildren(this);
        }

        internal string Value { get { return valueLabel.Text; } set { valueLabel.Text = value; } }
        internal string Description { get { return detailLabel.Text; } set { detailLabel.Text = value; } }
        internal string Title { get { return titleLabel.Text; } }
        internal bool Expandable
        {
            get { return expandable; }
            set
            {
                expandable = value;
                arrowLabel.Width = expandable ? 83 : 24;
                arrowLabel.Font = expandable
                    ? new Font("Segoe UI Semibold", 8f, FontStyle.Bold)
                    : new Font("Segoe UI", 17f);
                UpdateExpansionAppearance();
            }
        }
        internal bool Expanded
        {
            get { return expanded; }
            set
            {
                expanded = value;
                UpdateExpansionAppearance();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!expandable || !expanded) return;

            using (SolidBrush indicator = new SolidBrush(accent))
                e.Graphics.FillRectangle(indicator, 1, 13, 3, Height - 26);
        }

        private void WireChildren(Control parent)
        {
            // Labels sit on top of the row, so forward their events to keep the whole card clickable.
            foreach (Control child in parent.Controls)
            {
                child.Click += delegate { OnClick(EventArgs.Empty); };
                child.MouseEnter += delegate { SetHovered(true); };
                child.MouseLeave += delegate { SetHovered(ClientRectangle.Contains(PointToClient(Cursor.Position))); };
                WireChildren(child);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { SetHovered(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e)
        {
            SetHovered(ClientRectangle.Contains(PointToClient(Cursor.Position)));
            base.OnMouseLeave(e);
        }

        private void SetHovered(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            BackColor = hovered || (expandable && expanded) ? Render.CardHover : Render.Card;
            Invalidate(true);
        }

        private void UpdateExpansionAppearance()
        {
            arrowLabel.Text = expandable
                ? (expanded ? "HIDE  ⌃" : "SHOW  ›")
                : (expanded ? "⌄" : "›");
            arrowLabel.ForeColor = expandable && expanded ? accent : Render.Muted;
            BackColor = hovered || (expandable && expanded) ? Render.CardHover : Render.Card;
            Invalidate(true);
        }
    }
}
