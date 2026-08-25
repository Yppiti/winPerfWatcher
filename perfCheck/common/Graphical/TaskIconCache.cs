using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using perfCheck.Common.Tasks;

namespace perfCheck.Common.Graphical
{
    internal sealed class TaskIconCache : IDisposable
    {
        private readonly Dictionary<string, Image> icons = new Dictionary<string, Image>(
            StringComparer.OrdinalIgnoreCase);
        private readonly object syncRoot = new object();
        private readonly Image fallbackIcon = SystemIcons.Application.ToBitmap();
        private bool disposed;

        internal void Prepare(IEnumerable<RunningTaskInfo> processes)
        {
            foreach (string path in processes.Select(process => process.ExecutablePath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                lock (syncRoot)
                {
                    if (disposed) return;
                    if (icons.ContainsKey(path)) continue;
                }

                Image image = null;
                try
                {
                    if (File.Exists(path))
                    {
                        using (Icon icon = Icon.ExtractAssociatedIcon(path))
                        {
                            if (icon != null) image = icon.ToBitmap();
                        }
                    }
                }
                catch (Exception) { }

                lock (syncRoot)
                {
                    if (disposed)
                    {
                        if (image != null) image.Dispose();
                        return;
                    }

                    // Cache failures too; protected applications do not become readable on every refresh.
                    icons[path] = image;
                }
            }
        }

        internal Image Get(RunningTaskInfo process)
        {
            if (process == null || string.IsNullOrWhiteSpace(process.ExecutablePath)) return fallbackIcon;

            lock (syncRoot)
            {
                Image image;
                return !disposed && icons.TryGetValue(process.ExecutablePath, out image) && image != null
                    ? image : fallbackIcon;
            }
        }

        public void Dispose()
        {
            lock (syncRoot)
            {
                if (disposed) return;
                disposed = true;

                foreach (Image image in icons.Values)
                    if (image != null) image.Dispose();
                icons.Clear();
                fallbackIcon.Dispose();
            }
        }
    }
}
