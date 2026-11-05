using System.Globalization;

namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    // Add to your repository or a shared utilities class
public static class SapDurationHelper
    {
        /// <summary>
        /// Parses SAP HANA duration string to nullable int minutes.
        /// Handles null, empty, "0", and whitespace gracefully.
        /// </summary>
        public static int? ParseDuration(string durationStr)
        {
            if (string.IsNullOrWhiteSpace(durationStr) || durationStr.Trim() == "0")
                return null;

            return int.TryParse(durationStr, NumberStyles.Any, CultureInfo.InvariantCulture, out int result)
                ? result
                : null;
        }

        /// <summary>
        /// Calculates duration in minutes between two SAP timestamp strings.
        /// Returns null if either timestamp is invalid/missing.
        /// </summary>
        public static int? CalculateDurationMinutes(string scanInStr, string scanOutStr)
        {
            var scanIn = ParseSapTimestamp(scanInStr);
            var scanOut = ParseSapTimestamp(scanOutStr);

            if (!scanIn.HasValue || !scanOut.HasValue) return null;

            return (int)Math.Floor((scanOut.Value - scanIn.Value).TotalMinutes);
        }

        /// <summary>
        /// Parses SAP timestamp string (yyyyMMddHHmmss) to DateTime.
        /// </summary>
        public static DateTime? ParseSapTimestamp(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "0")
                return null;

            try
            {
                return DateTime.ParseExact(
                    value.Trim(),
                    "yyyyMMddHHmmss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal
                );
            }
            catch (Exception ex)
            {
                // Log warning but don't crash
                // _logger?.LogWarning(ex, "Failed to parse SAP timestamp: {Value}", value);
                return null;
            }
        }
    }
}
