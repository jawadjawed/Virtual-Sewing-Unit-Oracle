using System.Globalization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    internal static class OperationRows
    {
        public static string NameKey(string? name) => (name ?? string.Empty).Trim().ToUpperInvariant();

        
        public static string TypeKey(string? value)
        {
            var v = (value ?? string.Empty).Trim();
            return decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) && d == decimal.Truncate(d)
                ? decimal.Truncate(d).ToString(CultureInfo.InvariantCulture)
                : v;
        }

        
        public static List<NewOperationMaster> Ordered(IEnumerable<NewOperationMaster> rows) =>
            rows.OrderBy(r => long.TryParse(r.OpMId?.Trim(), out var n) ? n : long.MaxValue)
                .ThenBy(r => r.OpMId, StringComparer.OrdinalIgnoreCase)
                .ToList();

       
        public static List<NewMachineTypeLookupDto> TypesOf(IEnumerable<NewOperationMaster> rows, IDictionary<string, string>? names = null)
        {
            var result = new Dictionary<string, NewMachineTypeLookupDto>();
            foreach (var r in rows)
            {
                var id = r.MachineType?.Trim();
                if (string.IsNullOrEmpty(id)) continue;
                var key = TypeKey(id);
                if (result.ContainsKey(key)) continue;

                var name = r.MachineTypeName?.Trim() ?? "";
                if (name.Length == 0 && names != null && names.TryGetValue(key, out var n)) name = n;
                result[key] = new NewMachineTypeLookupDto { TypeId = id, TypeName = name.Length > 0 ? name : id };
            }
            return result.Values.OrderBy(t => t.TypeName, StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}