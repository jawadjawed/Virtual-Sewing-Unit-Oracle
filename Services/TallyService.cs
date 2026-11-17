using Virtual_Sweing_Unit_Web_Based.Data.Tally;
using Virtual_Sweing_Unit_Web_Based.Models.Tally;

public class TallyService
{
    private const int UniqueViolation = 301;   // HANA "unique constraint violated"

    private readonly CutPaperDataAccess _data;
    private readonly ILogger<TallyService> _logger;

    public TallyService(CutPaperDataAccess data, ILogger<TallyService> logger)
    {
        _data = data;
        _logger = logger;
    }

    public Task<List<(string Werks, string LineId, string FloorId, string LineName)>> GetLinesAsync()
        => _data.GetLinesAsync();

    // ------------------------------------------------------------------
    //  Size availability + assignment
    // ------------------------------------------------------------------
    public Task<List<SizeAvailabilityDto>> GetSizeAvailabilityAsync(string rngId)
        => _data.GetSizeAvailabilityAsync(rngId);

    public async Task<(bool Success, string Message)> AssignAsync(
        string rngId, string lineId, List<string> sizes, bool wholePaper, string userName)
    {
        var avail = await _data.GetSizeAvailabilityAsync(rngId);
        if (avail.Count == 0)
            return (false, $"'{rngId}' is not a valid cut-paper range.");

        if (wholePaper)
        {
            var blocked = avail.Where(a => a.Status != "Free").ToList();
            if (blocked.Count > 0)
                return (false, "Whole cut paper not possible. Already taken: " +
                               string.Join(", ", blocked.Select(b => $"{b.Size} ({b.AssignedLineName ?? "scanned"})")));
            sizes = avail.Select(a => a.Size).ToList();
        }

        sizes = (sizes ?? new()).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim())
                     .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (sizes.Count == 0)
            return (false, "Select at least one size.");

        var unknown = sizes.Except(avail.Select(a => a.Size), StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count > 0)
            return (false, $"Unknown size(s): {string.Join(", ", unknown)}");

        var taken = avail.Where(a => sizes.Contains(a.Size, StringComparer.OrdinalIgnoreCase) && a.Status != "Free").ToList();
        if (taken.Count > 0)
            return (false, "Not available: " + string.Join(", ", taken.Select(t =>
                t.Status == "Locked" ? $"{t.Size} (scanned inline)" : $"{t.Size} (on {t.AssignedLineName})")));

        try
        {
            await _data.InsertCutPaperScanAsync(rngId, lineId, userName, sizes);
            return (true, "Assigned.");
        }
        catch (Sap.Data.Hana.HanaException ex) when (ex.NativeError == UniqueViolation)   // lost the race
        {
            return (false, "Another user just assigned one of these sizes. Please reload the sizes.");
        }
    }
    public async Task<(List<CutPaperCardDto> Cards, int TotalCount, int PageNumber, int PageSize)>
    GetScannedCardsPagedAsync(int pageNumber, int pageSize, string? lineId, string? search,
                              string? style, string? poNo, DateTime? dateFrom, DateTime? dateTo)
    {
        var (rows, total) = await _data.GetScannedCardsPagedAsync(pageNumber, pageSize, lineId, search, style, poNo, dateFrom, dateTo);
        return (await BuildCardsAsync(rows), total, pageNumber, pageSize);
    }
    public async Task<(bool Success, string Message)> UpdateSizesAsync(
        string rngId, string lineId, List<string> newSizes, string userName)
    {
        var avail = await _data.GetSizeAvailabilityAsync(rngId);
        var current = avail.Where(a => a.AssignedLineId == lineId).ToList();
        var wanted = (newSizes ?? new()).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim())
                                        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (wanted.Count == 0)
            return (false, "A line must keep at least one size. Use Delete to remove the whole assignment.");

        var unknown = wanted.Except(avail.Select(a => a.Size), StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count > 0)
            return (false, $"Unknown size(s): {string.Join(", ", unknown)}");

        var toRemove = current.Where(c => !wanted.Contains(c.Size, StringComparer.OrdinalIgnoreCase)).ToList();
        var lockedRemoval = toRemove.Where(r => r.Status == "Locked").ToList();
        if (lockedRemoval.Count > 0)
            return (false, $"Cannot remove {string.Join(", ", lockedRemoval.Select(l => l.Size))}: bundles already scanned inline.");

        var toAdd = avail.Where(a => wanted.Contains(a.Size, StringComparer.OrdinalIgnoreCase)
                                  && a.AssignedLineId != lineId).ToList();
        var notFree = toAdd.Where(a => a.Status != "Free").ToList();
        if (notFree.Count > 0)
            return (false, $"Not available: {string.Join(", ", notFree.Select(n => n.Size))}");

        try
        {
            await _data.ReplaceLineSizesAsync(rngId, lineId, userName,
                toAdd.Select(a => a.Size).ToList(), toRemove.Select(r => r.Size).ToList());
            return (true, "Sizes updated.");
        }
        catch (Sap.Data.Hana.HanaException ex) when (ex.NativeError == UniqueViolation)
        {
            return (false, "Another user just assigned one of these sizes. Please reload the sizes.");
        }
        catch (InvalidOperationException ex)   // scanned between check and delete
        {
            return (false, ex.Message);
        }
    }

    // ------------------------------------------------------------------
    //  Per-line guards, delete, change line
    // ------------------------------------------------------------------
    public async Task<(bool CanModify, int ScannedCount)> CanModifyCutPaperAsync(string rngId, string lineId)
    {
        var n = await _data.GetScannedBundleCountAsync(rngId, lineId);
        return (n == 0, n);
    }

    public async Task<(bool Success, string Message)> DeleteCutPaperAsync(string rngId, string lineId)
    {
        var (canModify, scannedCount) = await CanModifyCutPaperAsync(rngId, lineId);
        if (!canModify)
            return (false, $"Cannot delete '{rngId}' — {scannedCount} bundle(s) already scanned inline.");

        await _data.DeleteCutPaperScanAsync(rngId, lineId);
        return (true, "Deleted.");
    }

    public async Task<(bool Success, string Message)> UpdateCutPaperLineAsync(
        string rngId, string currentLineId, string newLineId, string userName)
    {
        var (canModify, scannedCount) = await CanModifyCutPaperAsync(rngId, currentLineId);
        if (!canModify)
            return (false, $"Cannot update '{rngId}' — {scannedCount} bundle(s) already scanned inline.");

        await _data.UpdateCutPaperLineAsync(rngId, currentLineId, newLineId, userName);
        return (true, "Updated.");
    }

    // ------------------------------------------------------------------
    //  Cards
    // ------------------------------------------------------------------
    //private async Task<List<CutPaperCardDto>> BuildCardsAsync(List<ScanRow> scans)
    //{
    //    if (scans.Count == 0) return new();

    //    var rngIds = scans.Select(s => s.RngId).Distinct().ToList();
    //    var allBundles = await _data.GetBundlesByRangesAsync(rngIds);
    //    var bundlesByRange = allBundles.GroupBy(b => b.RngId).ToDictionary(g => g.Key, g => g.ToList());

    //    var allBndIds = allBundles.Select(b => b.BndId).Distinct().ToList();
    //    var scannedDict = await _data.GetScannedBundleDetailsAsync(allBndIds);
    //    var qcDict = await _data.GetQcDataForBundlesAsync(allBndIds);
    //    var refNoDict = await _data.GetRefNosAsync(rngIds);

    //    var cards = new List<CutPaperCardDto>();
    //    foreach (var row in scans)
    //    {
    //        if (!bundlesByRange.TryGetValue(row.RngId, out var all) || all.Count == 0)
    //        {
    //            _logger.LogWarning("Skipping scanned range {RngId} – no bundles found", row.RngId);
    //            continue;
    //        }

    //        var rangeSizes = all.Select(b => (b.SoSize ?? "").Trim()).Distinct().ToList();

    //        // Only this line's sizes (Sizes == null → whole range, used by Detail without a line).
    //        // Bundle objects are shared per range, so copy them per card.
    //        //var bundles = row.Sizes == null
    //        //    ? all
    //        //    : all.Where(b => row.Sizes.Contains((b.SoSize ?? "").Trim())).ToList();
    //        //if (bundles.Count == 0) continue;
    //        var rowSizes = row.Sizes?
    //.Where(s => !string.IsNullOrWhiteSpace(s))
    //.Select(s => s.Trim())
    //.ToHashSet(StringComparer.OrdinalIgnoreCase);

    //        // null/empty => legacy or whole-range row
    //        var bundles = (rowSizes == null || rowSizes.Count == 0)
    //            ? all
    //            : all.Where(b => rowSizes.Contains((b.SoSize ?? "").Trim())).ToList();

    //        if (bundles.Count == 0)
    //        {
    //            _logger.LogWarning("Range {RngId} line {LineId}: no bundles match sizes [{Sizes}]",
    //                row.RngId, row.LineId, string.Join(",", row.Sizes ?? new()));
    //            continue;
    //        }
    //        int totalPieces = 0, scannedPieces = 0, scannedCount = 0;
    //        foreach (var b in bundles)
    //        {
    //            totalPieces += b.Pieces;
    //            if (scannedDict.TryGetValue(b.BndId, out var d))
    //            {
    //                b.IsScanned = true; b.ScannedStatus = d.Status;
    //                b.InlineDate = d.InlineDate; b.InlineTime = d.InlineTime;
    //                b.OfflineDate = d.OfflineDate; b.OfflineTime = d.OfflineTime;
    //                scannedPieces += b.Pieces; scannedCount++;
    //            }
    //            if (qcDict.TryGetValue(b.BndId, out var qc)) { b.InspId = qc.InspId; b.QcDate = qc.QcDate; }
    //        }

    //        refNoDict.TryGetValue(row.RngId, out var refNo);
    //        var sizes = bundles.Select(b => (b.SoSize ?? "").Trim()).Distinct().OrderBy(s => s).ToList();

    //        cards.Add(new CutPaperCardDto
    //        {
    //            RngId = row.RngId,
    //            RefNo = refNo,
    //            LineId = row.LineId,
    //            LineName = row.LineName,
    //            ScanDate = row.ScanDate == DateTime.MinValue ? null : row.ScanDate,
    //            Sizes = sizes,
    //            IsWholePaper = sizes.Count == rangeSizes.Count,
    //            TotalBundles = bundles.Count,
    //            ScannedBundles = scannedCount,
    //            RemainingBundles = bundles.Count - scannedCount,
    //            TotalPieces = totalPieces,
    //            ScannedPieces = scannedPieces,
    //            RemainingPieces = totalPieces - scannedPieces,
    //            Bundles = bundles
    //        });
    //    }
    //    return cards;
    //}
    private async Task<List<CutPaperCardDto>> BuildCardsAsync(List<ScanRow> scans)
    {
        if (scans.Count == 0) return new();

        var rngIds = scans.Select(s => s.RngId).Distinct().ToList();
        var allBundles = await _data.GetBundlesByRangesAsync(rngIds);
        var bundlesByRange = allBundles.GroupBy(b => b.RngId).ToDictionary(g => g.Key, g => g.ToList());

        var allBndIds = allBundles.Select(b => b.BndId).Distinct().ToList();
        var scannedDict = await _data.GetScannedBundleDetailsAsync(allBndIds);
        var qcDict = await _data.GetQcDataForBundlesAsync(allBndIds);
        var refNoDict = await _data.GetRefNosAsync(rngIds);

        static List<string> Distinct(IEnumerable<string?> src) =>
            src.Where(s => !string.IsNullOrWhiteSpace(s))
               .Select(s => s!.Trim())
               .Distinct(StringComparer.OrdinalIgnoreCase)
               .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
               .ToList();

        var cards = new List<CutPaperCardDto>();
        foreach (var row in scans)
        {
            if (!bundlesByRange.TryGetValue(row.RngId, out var all) || all.Count == 0)
            {
                _logger.LogWarning("Skipping scanned range {RngId} – no bundles found", row.RngId);
                continue;
            }

            var rangeSizes = all.Select(b => (b.SoSize ?? "").Trim()).Distinct().ToList();

            var rowSizes = row.Sizes?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // null/empty => legacy or whole-range row
            var bundles = (rowSizes == null || rowSizes.Count == 0)
                ? all
                : all.Where(b => rowSizes.Contains((b.SoSize ?? "").Trim())).ToList();

            if (bundles.Count == 0)
            {
                _logger.LogWarning("Range {RngId} line {LineId}: no bundles match sizes [{Sizes}]",
                    row.RngId, row.LineId, string.Join(",", row.Sizes ?? new()));
                continue;
            }

            int totalPieces = 0, scannedPieces = 0, scannedCount = 0;
            foreach (var b in bundles)
            {
                totalPieces += b.Pieces;
                if (scannedDict.TryGetValue(b.BndId, out var d))
                {
                    b.IsScanned = true; b.ScannedStatus = d.Status;
                    b.InlineDate = d.InlineDate; b.InlineTime = d.InlineTime;
                    b.OfflineDate = d.OfflineDate; b.OfflineTime = d.OfflineTime;
                    scannedPieces += b.Pieces; scannedCount++;
                }
                if (qcDict.TryGetValue(b.BndId, out var qc)) { b.InspId = qc.InspId; b.QcDate = qc.QcDate; }
            }

            refNoDict.TryGetValue(row.RngId, out var refNo);
            var sizes = bundles.Select(b => (b.SoSize ?? "").Trim()).Distinct().OrderBy(s => s).ToList();

            // Style / PO / Color / WorkOrder / Customer breakdown
            var breakdown = bundles
                .GroupBy(b => new
                {
                    Customer = b.CustomerName ?? "",
                    WorkOrder = b.WorkOrder ?? "",
                    PoNo = b.PoNo ?? "",
                    Style = b.Style ?? "",
                    Color = b.FabricColor ?? ""
                })
                .Select(g => new CutPaperBreakdownDto
                {
                    Customer = string.IsNullOrEmpty(g.Key.Customer) ? null : g.Key.Customer,
                    WorkOrder = string.IsNullOrEmpty(g.Key.WorkOrder) ? null : g.Key.WorkOrder,
                    PoNo = string.IsNullOrEmpty(g.Key.PoNo) ? null : g.Key.PoNo,
                    Style = string.IsNullOrEmpty(g.Key.Style) ? null : g.Key.Style,
                    Color = string.IsNullOrEmpty(g.Key.Color) ? null : g.Key.Color,
                    TotalBundles = g.Count(),
                    ScannedBundles = g.Count(x => x.IsScanned),
                    TotalPieces = g.Sum(x => x.Pieces),
                    ScannedPieces = g.Where(x => x.IsScanned).Sum(x => x.Pieces)
                })
                .OrderBy(x => x.PoNo).ThenBy(x => x.Style).ThenBy(x => x.Color)
                .ToList();

            cards.Add(new CutPaperCardDto
            {
                RngId = row.RngId,
                RefNo = refNo,
                LineId = row.LineId,
                LineName = row.LineName,
                ScanDate = row.ScanDate == DateTime.MinValue ? null : row.ScanDate,
                Sizes = sizes,
                IsWholePaper = sizes.Count == rangeSizes.Count,
                TotalBundles = bundles.Count,
                ScannedBundles = scannedCount,
                RemainingBundles = bundles.Count - scannedCount,
                TotalPieces = totalPieces,
                ScannedPieces = scannedPieces,
                RemainingPieces = totalPieces - scannedPieces,

                // NEW
                Styles = Distinct(bundles.Select(b => b.Style)),
                PoNumbers = Distinct(bundles.Select(b => b.PoNo)),
                Colors = Distinct(bundles.Select(b => b.FabricColor)),
                WorkOrders = Distinct(bundles.Select(b => b.WorkOrder)),
                Customers = Distinct(bundles.Select(b => b.CustomerName)),
                JobCards = Distinct(bundles.Select(b => b.CjcNo)),
                Breakdown = breakdown,

                Bundles = bundles
            });
        }
        return cards;
    }



   

    // One line's card (after assign / update sizes / change line)
    public async Task<CutPaperCardDto?> GetLineCardAsync(string rngId, string lineId)
    {
        var row = await _data.GetScanRowAsync(rngId, lineId);
        return row == null ? null : (await BuildCardsAsync(new() { row })).FirstOrDefault();
    }

    // Detail page: with a lineId → that line's sizes; without → the whole range
    public async Task<CutPaperCardDto?> GetCutPaperTallyAsync(string rngId, string? lineId = null)
    {
        if (!string.IsNullOrWhiteSpace(lineId)) return await GetLineCardAsync(rngId, lineId);
        return (await BuildCardsAsync(new() { new ScanRow(rngId, null, null, DateTime.MinValue, null) })).FirstOrDefault();
    }
}