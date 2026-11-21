namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    /// Orders "Line 2" < "Line 10" < "Line 10 A" < "Line 10 B" < "Line 11". Never throws.
    public sealed class NaturalStringComparer1 : IComparer<string?>
    {
        public static readonly NaturalStringComparer Instance = new();

        private static bool IsDigit(char c) => c >= '0' && c <= '9';
            
        public int Compare(string? x, string? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            int i = 0, j = 0;
            while (i < x.Length && j < y.Length)
            {
                if (IsDigit(x[i]) && IsDigit(y[j]))
                {
                    int si = i, sj = j;
                    while (i < x.Length && IsDigit(x[i])) i++;
                    while (j < y.Length && IsDigit(y[j])) j++;

                    var a = x.AsSpan(si, i - si).TrimStart('0');
                    var b = y.AsSpan(sj, j - sj).TrimStart('0');

                    if (a.Length != b.Length) return a.Length.CompareTo(b.Length);
                    int c = a.CompareTo(b, StringComparison.Ordinal);
                    if (c != 0) return c;
                }
                else
                {
                    int c = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                    if (c != 0) return c;
                    i++; j++;
                }
            }
            return (x.Length - i).CompareTo(y.Length - j);
        }
    }
}