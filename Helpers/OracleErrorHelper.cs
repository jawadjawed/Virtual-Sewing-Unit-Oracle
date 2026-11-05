// Helpers/OracleErrorHelper.cs
using Oracle.ManagedDataAccess.Client;

namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    public static class OracleErrorHelper
    {
        public static string GetFriendlyMessage(OracleException ex)
        {
            return ex.Number switch
            {
                1 => "A record with this name already exists (Unique Constraint Violation).",
                1400 => "Required field cannot be null (Cannot insert NULL).",
                1403 => "No data found.",
                1722 => "Invalid number format.",
                1747 => "Invalid date format.",
                2291 => "Parent key not found (Invalid reference).",
                2292 => "Child record exists (Cannot delete parent).",
                12899 => "Value too large for column (exceeds maximum length).",
                942 => "Table or view does not exist.",
                12154 => "Could not resolve database connection (TNS error).",
                12541 => "Database listener not available.",
                12543 => "Database connection refused.",
                28002 => "Password will expire soon.",
                28001 => "Password has expired.",
                3113 => "End of file on communication channel (Connection lost).",
                3114 => "Not connected to Oracle.",
                1017 => "Invalid username/password.",
                1034 => "Oracle not available.",
                _ => $"Database error (ORA-{ex.Number}): {ex.Message}"
            };
        }

        public static bool IsConstraintViolation(OracleException ex) =>
            ex.Number == 1 || ex.Number == 2291 || ex.Number == 2292;

        public static bool IsNotFound(OracleException ex) =>
            ex.Number == 1403 || ex.Number == 942;

        public static bool IsConnectionError(OracleException ex) =>
            ex.Number == 12154 || ex.Number == 12541 || ex.Number == 12543 ||
            ex.Number == 3113 || ex.Number == 3114 || ex.Number == 1034;
    }
}