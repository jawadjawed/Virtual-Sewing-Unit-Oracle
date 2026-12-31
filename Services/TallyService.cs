using Virtual_Sweing_Unit_Web_Based.Data.Tally;
using Virtual_Sweing_Unit_Web_Based.Models.Tally;

public class TallyService
{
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
    public async Task<List<SizeAvailabilityDto>> GetSizeAvailabilityAsync(string rngId)
        => ToSizes(await _data.GetInductionRowsAsync(rngId));

    private static string SizeOf(InductionRow r) => (r.SizeName ?? "").Trim();

    private static List<SizeAvailabilityDto> ToSizes(List<InductionRow> rows) =>
        rows.GroupBy(SizeOf, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var assigned = g.FirstOrDefault(r => !string.IsNullOrEmpty(r.LineCode));
                return new SizeAvailabilityDto
                {
                    Size = g.Key,
                    TotalBundles = g.Sum(r => r.NosBundles),
                    TotalPieces = g.Sum(r => r.Qty),
                    ScannedBundles = g.Sum(r => r.InlineBundles),
                    AssignedLineId = assigned?.LineCode,
                    AssignedLineName = assigned?.LineName ?? assigned?.LineCode
                };
            })
            .ToList();

    private static List<string> Clean(List<string>? sizes) =>
        (sizes ?? new()).Where(s => !string.IsNullOrWhiteSpace(s))
                        .Select(s => s.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

    public async Task<(bool Success, string Message)> AssignAsync(
        string rngId, string lineId, List<string> sizes, bool wholePaper, string userName)
    {
        var rows = await _data.GetInductionRowsAsync(rngId);
        var avail = ToSizes(rows);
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

        sizes = Clean(sizes);
        if (sizes.Count == 0)
            return (false, "Select at least one size.");

        var unknown = sizes.Except(avail.Select(a => a.Size), StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count > 0)
            return (false, $"Unknown size(s): {string.Join(", ", unknown)}");

        var taken = avail.Where(a => sizes.Contains(a.Size, StringComparer.OrdinalIgnoreCase) && a.Status != "Free").ToList();
        if (taken.Count > 0)
            return (false, "Not available: " + string.Join(", ", taken.Select(t =>
                t.Status == "Locked" ? $"{t.Size} (scanned inline)" : $"{t.Size} (on {t.AssignedLineName})")));

        var toAssign = rows.Where(r => sizes.Contains(SizeOf(r), StringComparer.OrdinalIgnoreCase)).ToList();

        try
        {
            await _data.SaveLineRowsAsync(lineId, userName, toAssign, new());
            return (true, "Assigned.");
        }
        catch (InvalidOperationException ex)   // lost the race
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string Message)> UpdateSizesAsync(
        string rngId, string lineId, List<string> newSizes, string userName)
    {
        var rows = await _data.GetInductionRowsAsync(rngId);
        var wanted = Clean(newSizes);

        if (wanted.Count == 0)
            return (false, "A line must keep at least one size. Use Delete to remove the whole assignment.");

        var unknown = wanted.Except(rows.Select(SizeOf), StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count > 0)
            return (false, $"Unknown size(s): {string.Join(", ", unknown)}");

        bool Wanted(InductionRow r) => wanted.Contains(SizeOf(r), StringComparer.OrdinalIgnoreCase);

        var toRemove = rows.Where(r => r.LineCode == lineId && !Wanted(r)).ToList();
        var locked = toRemove.Where(r => r.InlineBundles > 0).ToList();
        if (locked.Count > 0)
            return (false, $"Cannot remove {string.Join(", ", locked.Select(SizeOf))}: bundles already scanned inline.");

        var toAdd = rows.Where(r => r.LineCode != lineId && Wanted(r)).ToList();
        var notFree = toAdd.Where(r => !string.IsNullOrEmpty(r.LineCode) || r.InlineBundles > 0).ToList();
        if (notFree.Count > 0)
            return (false, $"Not available: {string.Join(", ", notFree.Select(SizeOf).Distinct())}");

        try
        {
            await _data.SaveLineRowsAsync(lineId, userName, toAdd, toRemove);
            return (true, "Sizes updated.");
        }
        catch (InvalidOperationException ex)
        {
            return (false, ex.Message);
        }
    }

    // ------------------------------------------------------------------
    //  Per-line guards, delete, change line
    // ------------------------------------------------------------------
    private async Task<List<InductionRow>> GetLineRowsAsync(string rngId, string lineId) =>
        (await _data.GetInductionRowsAsync(rngId)).Where(r => r.LineCode == lineId).ToList();

    public async Task<(bool CanModify, int ScannedCount)> CanModifyCutPaperAsync(string rngId, string lineId)
    {
        var n = (await GetLineRowsAsync(rngId, lineId)).Sum(r => r.InlineBundles);
        return (n == 0, n);
    }

    public async Task<(bool Success, string Message)> DeleteCutPaperAsync(string rngId, string lineId)
    {
        var rows = await GetLineRowsAsync(rngId, lineId);
        if (rows.Count == 0)
            return (false, $"No scan record found for range '{rngId}' on this line.");

        var scanned = rows.Sum(r => r.InlineBundles);
        if (scanned > 0)
            return (false, $"Cannot delete '{rngId}' — {scanned} bundle(s) already scanned inline.");

        try
        {
            await _data.SaveLineRowsAsync(lineId, "", new(), rows);
            return (true, "Deleted.");
        }
        catch (InvalidOperationException ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string Message)> UpdateCutPaperLineAsync(
        string rngId, string currentLineId, string newLineId, string userName)
    {
        var rows = await GetLineRowsAsync(rngId, currentLineId);
        if (rows.Count == 0)
            return (false, $"No scan record found for range '{rngId}' on this line.");

        var scanned = rows.Sum(r => r.InlineBundles);
        if (scanned > 0)
            return (false, $"Cannot update '{rngId}' — {scanned} bundle(s) already scanned inline.");

        try
        {
            await _data.UpdateCutPaperLineAsync(rows, currentLineId, newLineId, userName);
            return (true, "Updated.");
        }
        catch (InvalidOperationException ex)
        {
            return (false, ex.Message);
        }
    }

    
    public async Task<(List<CutPaperCardDto> Cards, int TotalCount, int PageNumber, int PageSize)>
        GetScannedCardsPagedAsync(int pageNumber, int pageSize, string? lineId, string? search,
                                  string? style, string? poNo, DateTime? dateFrom, DateTime? dateTo)
    {
        var (rows, total) = await _data.GetScannedCardsPagedAsync(pageNumber, pageSize, lineId, search, style, poNo, dateFrom, dateTo);
        return (await BuildCardsAsync(rows), total, pageNumber, pageSize);
    }

    private static BundleTallyDto ToDto(BundleRow b)
    {
        var style = b.Style?.Trim();
        var name = b.StyleName?.Trim();
        if (!string.IsNullOrEmpty(name) && !string.Equals(name, style, StringComparison.OrdinalIgnoreCase))
            style = string.IsNullOrEmpty(style) ? name : $"{style} - {name}";

        return new BundleTallyDto
        {
            BndId = b.BndId.Trim(),
            RngId = b.RngId.Trim(),
            CjcNo = b.CjcNo,
            SoSize = b.SoSize?.Trim(),
            Pieces = b.Pieces,
            WorkOrder = b.WorkOrder?.Trim(),
            CustomerName = b.CustomerName?.Trim(),
            PoNo = b.PoNo?.Trim(),
            Style = style,
            FabricColor = b.FabricColor?.Trim(),
            IsScanned = b.InlineAt.HasValue,
            ScannedStatus = b.InlineAt.HasValue ? b.Status : null,
            InlineDate = b.InlineAt?.Date,
            InlineTime = b.InlineAt?.TimeOfDay,
            OfflineDate = b.OfflineAt?.Date,
            OfflineTime = b.OfflineAt?.TimeOfDay
        };
    }

    private static List<string> Distinct(IEnumerable<string?> src) =>
        [.. src.Where(s => !string.IsNullOrWhiteSpace(s))
           .Select(s => s!.Trim())
           .Distinct(StringComparer.OrdinalIgnoreCase)
           .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)];

    private async Task<List<CutPaperCardDto>> BuildCardsAsync(List<ScanRow> scans)
    {
        if (scans.Count == 0) return new();

        var rngIds = scans.Select(s => s.RngId).Distinct().ToList();
        var allRows = await _data.GetBundlesByRangesAsync(rngIds);
        var byRange = allRows.GroupBy(b => b.RngId).ToDictionary(g => g.Key, g => g.ToList());
        var qcDict = await _data.GetQcDataForBundlesAsync(allRows.Select(b => b.BndId).Distinct().ToList());

        var cards = new List<CutPaperCardDto>();
        foreach (var scan in scans)
        {
            if (!byRange.TryGetValue(scan.RngId, out var all))
            {
                _logger.LogWarning("Skipping range {RngId} – no bundles found", scan.RngId);
                continue;
            }

            // Without a line → the whole range (Detail page)
            var lineRows = string.IsNullOrEmpty(scan.LineId)
                ? all
                : all.Where(b => b.LineCode == scan.LineId).ToList();
            if (lineRows.Count == 0) continue;

            var bundles = lineRows.Select(ToDto).ToList();
            foreach (var b in bundles)
            {
                if (qcDict.TryGetValue(b.BndId, out var qc))
                {
                    b.InspId = qc.InspId;
                    b.QcDate = qc.QcDate;
                }
            }

            var rangeSizes = Distinct(all.Select(b => b.SoSize));
            var sizes = Distinct(bundles.Select(b => b.SoSize));
            var scanned = bundles.Where(b => b.IsScanned).ToList();

            var breakdown = bundles
                .GroupBy(b => (b.CustomerName, b.WorkOrder, b.PoNo, b.Style, b.FabricColor))
                .Select(g => new CutPaperBreakdownDto
                {
                    Customer = g.Key.CustomerName,
                    WorkOrder = g.Key.WorkOrder,
                    PoNo = g.Key.PoNo,
                    Style = g.Key.Style,
                    Color = g.Key.FabricColor,
                    TotalBundles = g.Count(),
                    ScannedBundles = g.Count(x => x.IsScanned),
                    TotalPieces = g.Sum(x => x.Pieces),
                    ScannedPieces = g.Where(x => x.IsScanned).Sum(x => x.Pieces)
                })
                .OrderBy(x => x.PoNo).ThenBy(x => x.Style).ThenBy(x => x.Color)
                .ToList();

            var scanDate = string.IsNullOrEmpty(scan.LineId) ? null : lineRows.Max(b => b.ScanDate);

            cards.Add(new CutPaperCardDto
            {
                RngId = scan.RngId,
                RefNo = string.Join(", ", Distinct(lineRows.Select(b => b.RefNo))),
                LineId = scan.LineId,
                LineName = string.IsNullOrEmpty(scan.LineId) ? null : lineRows[0].LineName ?? scan.LineId,
                ScanDate = scanDate,
                Sizes = sizes,
                IsWholePaper = sizes.Count == rangeSizes.Count,
                TotalBundles = bundles.Count,
                ScannedBundles = scanned.Count,
                RemainingBundles = bundles.Count - scanned.Count,
                TotalPieces = bundles.Sum(b => b.Pieces),
                ScannedPieces = scanned.Sum(b => b.Pieces),
                RemainingPieces = bundles.Sum(b => b.Pieces) - scanned.Sum(b => b.Pieces),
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
        => (await BuildCardsAsync([new ScanRow(rngId, lineId, null, DateTime.MinValue, null)])).FirstOrDefault();

    // Detail page: with a lineId → that line's sizes; without → the whole range
    public async Task<CutPaperCardDto?> GetCutPaperTallyAsync(string rngId, string? lineId = null)
    {
        if (!string.IsNullOrWhiteSpace(lineId)) return await GetLineCardAsync(rngId, lineId);
        return (await BuildCardsAsync([new ScanRow(rngId, null, null, DateTime.MinValue, null)])).FirstOrDefault();
    }
 }