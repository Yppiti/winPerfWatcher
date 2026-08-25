using System.Globalization;

namespace perfCheck.Common.Compute
{
    internal static class UnitFormatter
    {
        internal static string FormatBytes(double bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            int unit = 0;
            while (bytes >= 1024d && unit < units.Length - 1)
            {
                bytes /= 1024d;
                unit++;
            }

            return string.Format(CultureInfo.InvariantCulture,
                bytes >= 100 || unit == 0 ? "{0:0} {1}" : "{0:0.0} {1}", bytes, units[unit]);
        }

        internal static string FormatLinkSpeed(long bitsPerSecond)
        {
            if (bitsPerSecond <= 0) return "Unknown";
            return bitsPerSecond >= 1000000000L
                ? string.Format(CultureInfo.InvariantCulture, "{0:0.#} Gbps", bitsPerSecond / 1000000000d)
                : string.Format(CultureInfo.InvariantCulture, "{0:0} Mbps", bitsPerSecond / 1000000d);
        }
    }
}
