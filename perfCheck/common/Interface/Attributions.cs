using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using perfCheck.Common.Graphical;

namespace perfCheck
{
    public partial class mainInterface
    {
        private const string GraphIconSource = "https://www.flaticon.com/free-icons/graph";

        private void PopulateAttributionsPage()
        {
            AddDashboardControl(CreatePageHeading("Attributions",
                "Credits and license notices for third-party artwork used by Performance Watcher"), 0, 18);
            AddDashboardControl(CreateSectionHeading("Third-party artwork",
                "The following creators and services are acknowledged for their contributions."), 0, 11);

            RoundedPanel iconCard = new RoundedPanel
            {
                Height = 157,
                Padding = new Padding(18, 15, 18, 12)
            };

            Label iconHeading = CreateLabel("APPLICATION ICON", 8.2f, Render.Blue, true);
            iconHeading.Dock = DockStyle.Top;
            iconHeading.Height = 25;
            iconHeading.TextAlign = ContentAlignment.MiddleLeft;

            LinkLabel attributionLink = CreateAttributionLink(37, 10f);

            Label assetName = CreateLabel("Project asset: line-chart.ico", 8.8f, Render.Muted);
            assetName.Dock = DockStyle.Top;
            assetName.Height = 25;
            assetName.TextAlign = ContentAlignment.MiddleLeft;

            Label licenseNote = CreateLabel("This artwork remains subject to its applicable Flaticon license terms.",
                8.5f, Render.Muted);
            licenseNote.Dock = DockStyle.Top;
            licenseNote.Height = 25;
            licenseNote.TextAlign = ContentAlignment.MiddleLeft;

            iconCard.Controls.Add(licenseNote);
            iconCard.Controls.Add(assetName);
            iconCard.Controls.Add(attributionLink);
            iconCard.Controls.Add(iconHeading);
            AddDashboardControl(iconCard, 0, 12);
        }

        private LinkLabel CreateAttributionLink(int height, float fontSize)
        {
            LinkLabel attributionLink = new LinkLabel
            {
                Dock = DockStyle.Top,
                Height = height,
                Text = "Graph icons created by Kiranshastry - Flaticon",
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", fontSize),
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = Render.Blue,
                ActiveLinkColor = Render.Text,
                VisitedLinkColor = Render.Blue,
                BackColor = Render.Card
            };
            attributionLink.LinkClicked += delegate { OpenAttributionSource(); };
            return attributionLink;
        }

        private void OpenAttributionSource()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = GraphIconSource,
                    UseShellExecute = true
                });
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, "The attribution link could not be opened: " + exception.Message,
                    "Performance Watcher", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
