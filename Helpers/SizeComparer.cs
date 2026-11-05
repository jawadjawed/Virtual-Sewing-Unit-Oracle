using System.Globalization;
using System.Text.RegularExpressions;

namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    // Orders garment sizes: XXS < XS < S < M < L < XL < XXL(2XL) < 3XL ...,
    // then numeric sizes (28, 30, 32 ...), then anything else alphabetically.
    public sealed class SizeComparer : IComparer<string?>
    {
        public static readonly SizeComparer Instance = new();

        private static readonly Regex LetterSize =
            new(@"^(?:(\d+)X|(X*))(S|M|L)$", RegexOptions.Compiled);

        private static (int Group, decimal Rank, string Text) Key(string? size)
        {
            var s = (size ?? "").Trim().ToUpperInvariant();
            if (s.Length == 0) return (3, 0, s);              

            var m = LetterSize.Match(s);
            if (m.Success)
            {
                int n = m.Groups[1].Success
                    ? int.Parse(m.Groups[1].Value)            
                    : m.Groups[2].Value.Length;               

                decimal rank = m.Groups[3].Value switch
                {
                    "S" => -1 - n,
                    "M" => 0,
                    _ => 1 + n                                
                };
                return (0, rank, s);
            }

            if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var num))
                return (1, num, s);                          

            return (2, 0, s);                                 
        }

        public int Compare(string? x, string? y)
        {
            var a = Key(x);
            var b = Key(y);
            int r = a.Group.CompareTo(b.Group);
            if (r != 0) return r;
            r = a.Rank.CompareTo(b.Rank);
            return r != 0 ? r : string.CompareOrdinal(a.Text, b.Text);
        }
    }

   
}