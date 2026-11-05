using System.Runtime.CompilerServices;

namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    /// <summary>
    /// Helper class for converting between C# int IDs and SAP HANA NVARCHAR string IDs
    /// </summary>
    public static class SapIdConverter
    {
        /// <summary>
        /// Converts int ID to string for SAP HANA queries
        /// </summary>
        public static string ToSap(int id) => id.ToString();

        /// <summary>
        /// Converts string ID from SAP to int (with fallback to default)
        /// </summary>
        public static int FromSap(string? sapId, int defaultValue = 0, [CallerMemberName] string caller = "")
        {
            if (string.IsNullOrWhiteSpace(sapId))
                return defaultValue;

            if (!int.TryParse(sapId, out var result))
            {
                // Log warning for non-numeric SAP IDs (debug only)
                System.Diagnostics.Debug.WriteLine($"⚠️ [{caller}] Non-numeric SAP ID: '{sapId}' → using default {defaultValue}");
                return defaultValue;
            }
            return result;
        }

        /// <summary>
        /// Converts string ID from SAP to nullable int
        /// </summary>
        public static int? FromSapNullable(string? sapId)
        {
            if (string.IsNullOrWhiteSpace(sapId))
                return null;

            return int.TryParse(sapId, out var result) ? result : null;
        }

        /// <summary>
        /// Safe equality comparison between int and SAP string ID
        /// </summary>
        public static bool Equals(int intId, string? sapId) =>
            ToSap(intId).Equals(sapId, StringComparison.OrdinalIgnoreCase);
    }
}