//namespace Virtual_Sweing_Unit_Web_Based.Helpers
//{
//    public static class EmployeeLineAccessHelper
//    {
//        private const int MinEmpId = 100000;
//        private const int MaxEmpId = 100100; // inclusive -> Line1..Line101

//        /// <summary>
//        /// True + lineNumber (1-based) if empId falls in the restricted range.
//        /// False means "no restriction, show all lines".
//        /// </summary>
//        public static bool TryGetRestrictedLineNumber(string? empId, out int lineNumber)
//        {
//            lineNumber = 0;

//            if (string.IsNullOrWhiteSpace(empId)) return false;
//            if (!int.TryParse(empId, out var id)) return false;
//            if (id < MinEmpId || id > MaxEmpId) return false;

//            lineNumber = id - MinEmpId + 1; // 100000 -> 1, 100001 -> 2 ... 100100 -> 101
//            return true;
//        }
//    }
//}

namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    public static class EmployeeLineAccessHelper
    {
        private const int MinEmpId = 100000;
        private const int MaxEmpId = 100100;
        private const int LinesPerBlock = 5;

        public static bool TryGetRestrictedLineNumbers(string? empId, out List<int> lineNumbers)
        {
            lineNumbers = new List<int>();

            if (string.IsNullOrWhiteSpace(empId)) return false;
            if (!int.TryParse(empId, out var id)) return false;
            if (id < MinEmpId || id > MaxEmpId) return false;

            int block = id - MinEmpId;                 // 0-based block index
            int startLine = block * LinesPerBlock + 1;  // first line number in this employee's block

            for (int i = 0; i < LinesPerBlock; i++)
                lineNumbers.Add(startLine + i);

            return true;
        }


        public static bool TryGetRestrictedLineNames(string? empId, out HashSet<string> lineNames)
        {
            lineNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!TryGetRestrictedLineNumbers(empId, out var numbers))
                return false;

            foreach (var n in numbers)
                lineNames.Add($"Line {n}");

            return true;
        }
    }
}