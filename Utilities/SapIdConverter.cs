using System;

namespace Virtual_Sweing_Unit_Web_Based.Utilities
{
    /// <summary>
    /// Handles safe conversion between int (API/View layer) and string (SAP HANA NVARCHAR layer)
    /// </summary>
    public static class SapIdConverter
    {
        /// <summary>Convert int → string for SAP HANA storage</summary>
        public static string ToSap(int id) => id.ToString();

        /// <summary>Convert int? → string? for SAP HANA storage (handles null)</summary>
        public static string? ToSapNullable(int? id) => id?.ToString();

        /// <summary>Convert string → int for API/View layer</summary>
        public static int FromSap(string value, string fieldName = "ID")
        {
            if (int.TryParse(value, out var result))
                return result;
            throw new InvalidDataException($"Invalid {fieldName} format: '{value ?? "null"}'");
        }

        /// <summary>Convert string? → int? for API/View layer (handles null)</summary>
        public static int? FromSapNullable(string? value, string fieldName = "ID")
        {
            if (string.IsNullOrEmpty(value)) return null;
            return FromSap(value, fieldName);
        }
    }
}