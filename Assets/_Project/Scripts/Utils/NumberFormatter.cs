using System;
using System.Text;

namespace ScrapRecyclingFactoryTycoon.Utils
{
    /// <summary>
    /// Formats large idle-tycoon numbers (K, M, B, T, aa, ab...) and timer durations
    /// without unnecessary allocations in UI updates.
    /// </summary>
    public static class NumberFormatter
    {
        private static readonly string[] BaseSuffixes = { "", "K", "M", "B", "T" };

        /// <summary>
        /// Formats a double value into compact idle notation (e.g., 150, 1.25K, 3.4M, 1.2aa).
        /// </summary>
        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return "0";

            if (value < 0)
                return "-" + Format(-value);

            if (value < 1000.0)
                return Math.Floor(value).ToString("0");

            int tier = (int)Math.Floor(Math.Log10(value) / 3.0);
            double scaled = value / Math.Pow(1000.0, tier);

            // Handle floating-point boundary where 999.999 rounds to 1000
            if (scaled >= 999.995)
            {
                tier++;
                scaled /= 1000.0;
            }

            string suffix = GetSuffix(tier);
            return scaled >= 100.0
                ? scaled.ToString("0.#") + suffix
                : scaled.ToString("0.##") + suffix;
        }

        /// <summary>
        /// Formats currency with a leading dollar symbol.
        /// </summary>
        public static string FormatCurrency(double value) => "$" + Format(value);

        /// <summary>
        /// Formats remaining seconds into readable mm:ss or Xh Ym strings.
        /// </summary>
        public static string FormatDuration(float totalSeconds)
        {
            int secs = Math.Max(0, (int)Math.Ceiling(totalSeconds));
            if (secs >= 3600)
            {
                int hours = secs / 3600;
                int mins = (secs % 3600) / 60;
                return $"{hours}h {mins:00}m";
            }

            int m = secs / 60;
            int s = secs % 60;
            return $"{m:00}:{s:00}";
        }

        private static string GetSuffix(int tier)
        {
            if (tier < BaseSuffixes.Length)
                return BaseSuffixes[tier];

            int idx = tier - BaseSuffixes.Length;
            int first = idx / 26;
            int second = idx % 26;

            var sb = new StringBuilder(3);
            if (first >= 26)
            {
                int zero = first / 26 - 1;
                sb.Append((char)('a' + (zero % 26)));
                first %= 26;
            }
            sb.Append((char)('a' + first));
            sb.Append((char)('a' + second));
            return sb.ToString();
        }
    }
}
