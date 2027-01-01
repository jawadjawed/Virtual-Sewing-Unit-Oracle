//using System.Globalization;
//using Virtual_Sweing_Unit_Web_Based.Data.Repository;
//using Virtual_Sweing_Unit_Web_Based.Helpers;

//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

//using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

//namespace Virtual_Sweing_Unit_Web_Based.Services
//{


//    public class InductionReportService : IInductionReportService
//    {
//        private readonly IInductionReportRepository _repo;

//        public InductionReportService(IInductionReportRepository repo) => _repo = repo;

//        public async Task<InductionFilterOptions> GetFilterOptionsAsync(InductionReportFilter f)
//        {
//            var combos = await _repo.GetFilterCombosAsync(f.FromDate, f.ToDate);

//            static bool Eq(string value, string? selected) =>
//                string.IsNullOrWhiteSpace(selected) ||
//                string.Equals(value, selected.Trim(), StringComparison.OrdinalIgnoreCase);

//            List<string> Pick(Func<InductionFilterRaw, string> field, Func<InductionFilterRaw, bool> others) =>
//                combos.Where(others)
//                      .Select(field)
//                      .Where(v => !string.IsNullOrWhiteSpace(v))
//                      .Distinct(StringComparer.OrdinalIgnoreCase)
//                      .OrderBy(v => v, NaturalStringComparer.Instance)
//                      .ToList();

//            return new InductionFilterOptions
//            {
//                Lines = Pick(c => c.LineName, c => Eq(c.CustomerName, f.Customer) && Eq(c.Style, f.Style) && Eq(c.PoNo, f.PoNo) && Eq(c.WorkOrder, f.WorkOrder)),
//                Customers = Pick(c => c.CustomerName, c => Eq(c.LineName, f.Line) && Eq(c.Style, f.Style) && Eq(c.PoNo, f.PoNo) && Eq(c.WorkOrder, f.WorkOrder)),
//                Styles = Pick(c => c.Style, c => Eq(c.LineName, f.Line) && Eq(c.CustomerName, f.Customer) && Eq(c.PoNo, f.PoNo) && Eq(c.WorkOrder, f.WorkOrder)),
//                Pos = Pick(c => c.PoNo, c => Eq(c.LineName, f.Line) && Eq(c.CustomerName, f.Customer) && Eq(c.Style, f.Style) && Eq(c.WorkOrder, f.WorkOrder)),
//                WorkOrders = Pick(c => c.WorkOrder, c => Eq(c.LineName, f.Line) && Eq(c.CustomerName, f.Customer) && Eq(c.Style, f.Style) && Eq(c.PoNo, f.PoNo))
//            };
//        }
//        public async Task<InductionReportResponse> GetReportAsync(InductionReportFilter filter)
//        {
//            var raw = await _repo.GetInductionReportAsync(filter);

//            // Size columns come from the data itself, in garment order (S, M, L, XL, 2XL, 3XL ...)
//            string SizeLabel(string? s) => string.IsNullOrWhiteSpace(s) ? "-" : s.Trim().ToUpperInvariant();

//            var sizes = raw.Select(r => SizeLabel(r.Size))
//                           .Distinct()
//                           .OrderBy(s => s, SizeComparer.Instance)
//                           .ToList();

//            // Distinct, sorted values joined for display: "A / B"
//            static string JoinDistinct(IEnumerable<string> values) =>
//                string.Join(" / ", values
//                    .Where(v => !string.IsNullOrWhiteSpace(v))
//                    .Distinct(StringComparer.OrdinalIgnoreCase)
//                    .OrderBy(v => v, NaturalStringComparer.Instance));

//            const char Sep = '\u001f';   // separator that cannot appear in the data

//            IEnumerable<IGrouping<string, InductionReportRaw>> groups = filter.GroupByLine
//                ? raw.GroupBy(r => $"{r.InDate}{Sep}{r.LineName}")
//                : raw.GroupBy(r => string.Join(Sep, r.InDate, r.LineName, r.CustomerName,
//                                               r.PoNo, r.Style, r.GarmentDescription, r.FabricColor));

//            var rows = groups
//                .Select(g =>
//                {
//                    var first = g.First();
//                    var row = new InductionReportRow
//                    {
//                        Date = DateTime.TryParseExact(first.InDate, "yyyyMMdd",
//                                   CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null,
//                        LineName = first.LineName,
//                        CustomerName = JoinDistinct(g.Select(x => x.CustomerName)),
//                        PoNo = JoinDistinct(g.Select(x => x.PoNo)),
//                        Style = JoinDistinct(g.Select(x => x.Style)),
//                        GarmentDescription = JoinDistinct(g.Select(x => x.GarmentDescription)),
//                        FabricColor = JoinDistinct(g.Select(x => x.FabricColor)),
//                        InductionIn = g.Sum(x => x.InPieces),
//                        InductionOut = g.Sum(x => x.OutPieces)
//                    };
//                    row.Wip = row.InductionIn - row.InductionOut;

//                    foreach (var s in g.GroupBy(x => SizeLabel(x.Size)))
//                        row.Sizes[s.Key] = s.Sum(x => x.InPieces);

//                    return row;
//                })
//                .OrderBy(r => r.Date)
//                .ThenBy(r => r.LineName, NaturalStringComparer.Instance)
//                .ThenBy(r => r.CustomerName, NaturalStringComparer.Instance)
//                .ThenBy(r => r.PoNo, NaturalStringComparer.Instance)
//                .ThenBy(r => r.Style, NaturalStringComparer.Instance)
//                .ThenBy(r => r.FabricColor, NaturalStringComparer.Instance)
//                .ToList();

//            //var rows = raw
//            //    .GroupBy(r => new { r.InDate, r.CustomerName, r.PoNo, r.Style, r.GarmentDescription, r.FabricColor })
//            //    .Select(g =>
//            //    {
//            //        var row = new InductionReportRow
//            //        {
//            //            Date = DateTime.TryParseExact(g.Key.InDate, "yyyyMMdd",
//            //                       CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null,
//            //            CustomerName = g.Key.CustomerName,
//            //            PoNo = g.Key.PoNo,
//            //            Style = g.Key.Style,
//            //            GarmentDescription = g.Key.GarmentDescription,
//            //            FabricColor = g.Key.FabricColor,
//            //            InductionIn = g.Sum(x => x.InPieces),
//            //            InductionOut = g.Sum(x => x.OutPieces)
//            //        };
//            //        row.Wip = row.InductionIn - row.InductionOut;

//            //        foreach (var s in g.GroupBy(x => SizeLabel(x.Size)))
//            //            row.Sizes[s.Key] = s.Sum(x => x.InPieces);

//            //        return row;
//            //    })
//            //    .OrderBy(r => r.Date)
//            //    .ThenBy(r => r.CustomerName, NaturalStringComparer.Instance)
//            //    .ThenBy(r => r.PoNo, NaturalStringComparer.Instance)
//            //    .ThenBy(r => r.Style, NaturalStringComparer.Instance)
//            //    .ThenBy(r => r.FabricColor, NaturalStringComparer.Instance)
//            //    .ToList();

//            return new InductionReportResponse
//            {
//                Sizes = sizes,
//                Rows = rows,
//                SizeTotals = sizes.ToDictionary(s => s, s => rows.Sum(r => r.Sizes.GetValueOrDefault(s))),
//                TotalIn = rows.Sum(r => r.InductionIn),
//                TotalOut = rows.Sum(r => r.InductionOut),
//                TotalWip = rows.Sum(r => r.Wip)
//            };
//        }
//    }
//}





using System.Globalization;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Helpers;

using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Services
{


    public class InductionReportService : IInductionReportService
    {
        private readonly IInductionReportRepository _repo;

        public InductionReportService(IInductionReportRepository repo) => _repo = repo;

        public async Task<InductionFilterOptions> GetFilterOptionsAsync(InductionReportFilter f)
        {
            var combos = await _repo.GetFilterCombosAsync(f.FromDate, f.ToDate);

            //static bool Eq(string value, string? selected) =>
            //    string.IsNullOrWhiteSpace(selected) ||
            //    string.Equals(value, selected.Trim(), StringComparison.OrdinalIgnoreCase);
            // static bool EqLine(string value, List<string>? selected) =>
            //    selected == null ||
            //  selected.Count == 0 ||
            // selected.Any(line =>
            //string.Equals(value, line.Trim(), StringComparison.OrdinalIgnoreCase));
            static bool Eq(string value, List<string>? selected) =>
               selected == null ||
               selected.Count == 0 ||
               selected.Any(item =>
            string.Equals(value, item.Trim(), StringComparison.OrdinalIgnoreCase));

            List<string> Pick(Func<InductionFilterRaw, string> field, Func<InductionFilterRaw, bool> others) =>
                combos.Where(others)
                      .Select(field)
                      .Where(v => !string.IsNullOrWhiteSpace(v))
                      .Distinct(StringComparer.OrdinalIgnoreCase)
                      .OrderBy(v => v, NaturalStringComparer.Instance)
                      .ToList();

            return new InductionFilterOptions
            {
                Lines = Pick(c => c.LineName, c => Eq(c.CustomerName, f.Customer) && Eq(c.Style, f.Style) && Eq(c.PoNo, f.PoNo) && Eq(c.WorkOrder, f.WorkOrder)),
                Customers = Pick(c => c.CustomerName, c => Eq(c.LineName, f.Line) && Eq(c.Style, f.Style) && Eq(c.PoNo, f.PoNo) && Eq(c.WorkOrder, f.WorkOrder)),
                Styles = Pick(c => c.Style, c => Eq(c.LineName, f.Line) && Eq(c.CustomerName, f.Customer) && Eq(c.PoNo, f.PoNo) && Eq(c.WorkOrder, f.WorkOrder)),
                Pos = Pick(c => c.PoNo, c => Eq(c.LineName, f.Line) && Eq(c.CustomerName, f.Customer) && Eq(c.Style, f.Style) && Eq(c.WorkOrder, f.WorkOrder)),
                WorkOrders = Pick(c => c.WorkOrder, c => Eq(c.LineName, f.Line) && Eq(c.CustomerName, f.Customer) && Eq(c.Style, f.Style) && Eq(c.PoNo, f.PoNo)),
                FabricColors = Pick(c => c.FabricColor, c => Eq(c.LineName, f.Line) && Eq(c.CustomerName, f.Customer) && Eq(c.Style, f.Style) && Eq(c.PoNo, f.PoNo) && Eq(c.WorkOrder, f.WorkOrder)),
            };
        }
        public async Task<InductionReportResponse> GetReportAsync(InductionReportFilter filter)
        {
            var raw = await _repo.GetInductionReportAsync(filter);

            // Size columns come from the data itself, in garment order (S, M, L, XL, 2XL, 3XL ...)
            string SizeLabel(string? s) => string.IsNullOrWhiteSpace(s) ? "-" : s.Trim().ToUpperInvariant();

            var sizes = raw.Select(r => SizeLabel(r.Size))
                           .Distinct()
                           .OrderBy(s => s, SizeComparer.Instance)
                           .ToList();

            // Distinct, sorted values joined for display: "A / B"
            static string JoinDistinct(IEnumerable<string> values) =>
                string.Join(" / ", values
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(v => v, NaturalStringComparer.Instance));

            const char Sep = '\u001f';   // separator that cannot appear in the data

            IEnumerable<IGrouping<string, InductionReportRaw>> groups = filter.GroupByLine
                ? raw.GroupBy(r => $"{r.InDate}{Sep}{r.LineName}")
                : raw.GroupBy(r => string.Join(Sep, r.InDate, r.LineName, r.CustomerName,
                                               r.PoNo, r.Style, r.GarmentDescription, r.FabricColor));

            var rows = groups
                .Select(g =>
                {
                    var first = g.First();
                    var row = new InductionReportRow
                    {
                        Date = DateTime.TryParseExact(first.InDate, "yyyyMMdd",
                                   CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null,
                        LineName = first.LineName,
                        CustomerName = JoinDistinct(g.Select(x => x.CustomerName)),
                        PoNo = JoinDistinct(g.Select(x => x.PoNo)),
                        Style = JoinDistinct(g.Select(x => x.Style)),
                        GarmentDescription = JoinDistinct(g.Select(x => x.GarmentDescription)),
                        FabricColor = JoinDistinct(g.Select(x => x.FabricColor)),
                        InductionIn = g.Sum(x => x.InPieces),
                        InductionOut = g.Sum(x => x.OutPieces)
                    };
                    row.Wip = row.InductionIn - row.InductionOut;

                    foreach (var s in g.GroupBy(x => SizeLabel(x.Size)))
                    {
                        row.Sizes[s.Key] = s.Sum(x => x.InPieces);
                        row.OutSizes[s.Key] = s.Sum(x => x.OutPieces);
                    }
                    return row;
                })
                .OrderBy(r => r.Date)
                .ThenBy(r => r.LineName, NaturalStringComparer.Instance)
                .ThenBy(r => r.CustomerName, NaturalStringComparer.Instance)
                .ThenBy(r => r.PoNo, NaturalStringComparer.Instance)
                .ThenBy(r => r.Style, NaturalStringComparer.Instance)
                .ThenBy(r => r.FabricColor, NaturalStringComparer.Instance)
                .ToList();

            //var rows = raw
            //    .GroupBy(r => new { r.InDate, r.CustomerName, r.PoNo, r.Style, r.GarmentDescription, r.FabricColor })
            //    .Select(g =>
            //    {
            //        var row = new InductionReportRow
            //        {
            //            Date = DateTime.TryParseExact(g.Key.InDate, "yyyyMMdd",
            //                       CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null,
            //            CustomerName = g.Key.CustomerName,
            //            PoNo = g.Key.PoNo,
            //            Style = g.Key.Style,
            //            GarmentDescription = g.Key.GarmentDescription,
            //            FabricColor = g.Key.FabricColor,
            //            InductionIn = g.Sum(x => x.InPieces),
            //            InductionOut = g.Sum(x => x.OutPieces)
            //        };
            //        row.Wip = row.InductionIn - row.InductionOut;

            //        foreach (var s in g.GroupBy(x => SizeLabel(x.Size)))
            //            row.Sizes[s.Key] = s.Sum(x => x.InPieces);

            //        return row;
            //    })
            //    .OrderBy(r => r.Date)
            //    .ThenBy(r => r.CustomerName, NaturalStringComparer.Instance)
            //    .ThenBy(r => r.PoNo, NaturalStringComparer.Instance)
            //    .ThenBy(r => r.Style, NaturalStringComparer.Instance)
            //    .ThenBy(r => r.FabricColor, NaturalStringComparer.Instance)
            //    .ToList();

            return new InductionReportResponse
            {
                Sizes = sizes,
                Rows = rows,
                SizeTotals = sizes.ToDictionary(s => s, s => rows.Sum(r => r.Sizes.GetValueOrDefault(s))),
                OutSizeTotals = sizes.ToDictionary(s => s, s => rows.Sum(r => r.OutSizes.GetValueOrDefault(s))),
                TotalIn = rows.Sum(r => r.InductionIn),
                TotalOut = rows.Sum(r => r.InductionOut),
                TotalWip = rows.Sum(r => r.Wip)
            };
        }
    }
}