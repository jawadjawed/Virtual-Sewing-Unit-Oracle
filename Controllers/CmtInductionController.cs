// Controllers/CmtInductionController.cs
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Services.Cmt;
using Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin,Inline")]
    public class CmtInductionController : Controller
    {
        // Must match the claim type your login code adds for the employee ID.
        private const string EmpIdClaimType = "EmpId";

        private readonly CmtInductionService _cmtService;
        private readonly SapHanaDataAccess _sapData;
        private readonly ILogger<CmtInductionController> _logger;

        // Employee ID from the logged-in user's claims. Deliberately no fallback to the username:
        // writing a username into SCAN_BY would put the wrong kind of value in the table.
        private string? CurrentEmpId
        {
            get
            {
                var v = User?.FindFirst(EmpIdClaimType)?.Value;
                return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
            }
        }

        public CmtInductionController(
            CmtInductionService cmtService,
            SapHanaDataAccess sapData,
            ILogger<CmtInductionController> logger)
        {
            _cmtService = cmtService;
            _sapData = sapData;
            _logger = logger;
        }

        [HttpGet]
        [Route("cmt-induction")]
        public async Task<IActionResult> Index(string werks = "1300", string floorId = "", string lineId = "")
        {
            try
            {
                var model = await _cmtService.GetInductionViewModelAsync(werks, floorId, lineId);
                return View(model);
            }
            catch (Exception ex)
            {
                // Log the details; do not send stack traces, file paths or SQL to the browser
                _logger.LogError(ex, "Failed to load CMT induction page");
                return StatusCode(500, "Unable to load the induction page. Please try again or contact support.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("cmt-induction")]
        public async Task<IActionResult> Index(InductionViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model = await _cmtService.GetInductionViewModelAsync(model.Werks, model.FloorId, model.LineId);
                return View(model);
            }

            var result = await _cmtService.ProcessInductionAsync(model, CurrentEmpId);

            TempData["Message"] = result.Message;
            TempData["MessageType"] = result.Success ? "success" : "error";

            return RedirectToAction(nameof(Index), new
            {
                werks = model.Werks,
                floorId = model.FloorId,
                lineId = model.LineId
            });
        }

        [HttpPost]
        [Route("cmt-induction/scan")]
        [HasPermission("Inline", "Insert")]
        public async Task<IActionResult> ScanBundle([FromBody] BundleScanRequest request)
        {
            var result = await _cmtService.ScanAndInductAsync(request, CurrentEmpId);
            return Json(result);
        }

        [HttpGet]
        [Route("cmt-induction/lines")]
        public async Task<IActionResult> GetLines(string werks, string floorId, CancellationToken ct)
        {
            var lines = await _sapData.GetLineListAsync(werks, floorId, ct);
            return Json(lines);
        }

        // Grid for the selected floor/line. The partial now receives a ScanSummary (rows + totals).
        [HttpGet]
        [Route("cmt-induction/refresh")]
        public async Task<IActionResult> RefreshData(string werks, string floorId, string lineId, CancellationToken ct)
        {
            _logger.LogInformation("RefreshData called with: Werks={Werks}, FloorId={FloorId}, LineId={LineId}",
                werks, floorId, lineId);

            if (string.IsNullOrEmpty(werks) || string.IsNullOrEmpty(floorId) || string.IsNullOrEmpty(lineId))
                return BadRequest("Missing required parameters");

            var summary = await _sapData.GetScannedBundlesAsync(werks, floorId, lineId, limit: 100, ct: ct);
            _logger.LogInformation("Retrieved {Count} records", summary.Items.Count);

            return PartialView("_TargetGrid", summary);
        }

        // ===================== HISTORY =====================

        // General search box: matches bundle, induction no, cut range, job card, style code/name, PO and work order
        private static List<ScannedBundleItem> ApplySearch(List<ScannedBundleItem> data, string? searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm)) return data;

            searchTerm = searchTerm.Trim().ToLower();
            return data.Where(x =>
                (x.BndId?.ToLower().Contains(searchTerm) ?? false) ||
                (x.InductionNo?.ToLower().Contains(searchTerm) ?? false) ||
                (x.RngId?.ToLower().Contains(searchTerm) ?? false) ||
                (x.CjcNo?.ToLower().Contains(searchTerm) ?? false) ||
                (x.StyleCode?.ToLower().Contains(searchTerm) ?? false) ||
                (x.StyleName?.ToLower().Contains(searchTerm) ?? false) ||
                (x.PoNo?.ToLower().Contains(searchTerm) ?? false) ||
                (x.WorkOrder?.ToLower().Contains(searchTerm) ?? false)
            ).ToList();
        }

        private static string FormatDuration(DateTime? from, DateTime? to)
        {
            if (!from.HasValue || !to.HasValue) return "-";

            var d = to.Value - from.Value;
            if (d.TotalSeconds < 0) return "Invalid";
            if (d.TotalDays >= 1) return $"{(int)d.TotalDays}d {d.Hours}h {d.Minutes}m";
            return $"{d.Hours}h {d.Minutes}m";
        }

        [HttpGet]
        [Route("cmt-induction/history/print")]
        public async Task<IActionResult> PrintHistory(
            string? selectedWerks,
            string? selectedFloorId,
            string? selectedLineId,
            DateTime? fromDate,
            DateTime? toDate,
            string? searchTerm,
            string? statusFilter,
            string? styleFilter,
            string? poFilter,
            string? dateFilterType = "Inline",
            CancellationToken ct = default)
        {
            var history = await _sapData.GetInductionHistoryAsync(
                selectedWerks, selectedFloorId, selectedLineId,
                fromDate, toDate, statusFilter, dateFilterType,
                limit: 100000, style: styleFilter, po: poFilter, ct: ct);

            // Header labels: names instead of IDs (same "1300" default as the History page)
            var werks = string.IsNullOrEmpty(selectedWerks) ? "1300" : selectedWerks;

            var floorLabel = "All Floors";
            if (!string.IsNullOrEmpty(selectedFloorId))
            {
                var name = await _sapData.GetFloorNameAsync(werks, selectedFloorId, ct);
                floorLabel = string.IsNullOrWhiteSpace(name) ? selectedFloorId : name.Trim();
            }

            var lineLabel = "All Lines";
            if (!string.IsNullOrEmpty(selectedLineId))
            {
                // Rows are already filtered by this line, so any row carries its name
                var name = history.Items.FirstOrDefault()?.LineName;
                if (string.IsNullOrWhiteSpace(name) && !string.IsNullOrEmpty(selectedFloorId))
                    name = await _sapData.GetLineNameAsync(werks, selectedFloorId, selectedLineId, ct);
                lineLabel = string.IsNullOrWhiteSpace(name) ? selectedLineId : name.Trim();
            }

            var filtered = ApplySearch(history.Items, searchTerm);

            ViewData["PlantLabel"] = string.IsNullOrEmpty(selectedWerks) ? "All Plants" : selectedWerks;
            ViewData["FloorLabel"] = floorLabel;
            ViewData["LineLabel"] = lineLabel;
            ViewData["TotalBundles"] = filtered.Count;
            ViewData["TotalPcs"] = filtered.Sum(x => x.Pcs);

            var model = new InductionHistoryViewModel
            {
                Inductions = filtered,
                SelectedWerks = selectedWerks,
                SelectedFloorId = selectedFloorId,
                SelectedLineId = selectedLineId,
                StyleFilter = styleFilter,
                PoFilter = poFilter
            };

            return PartialView("_PrintHistoryPartial", model);
        }

        [HttpGet]
        [Route("cmt-induction/history")]
        public async Task<IActionResult> History(
            string? selectedWerks,
            string? selectedFloorId,
            string? selectedLineId,
            DateTime? fromDate,
            DateTime? toDate,
            string? searchTerm,
            string? statusFilter,
            string? styleFilter,
            string? poFilter,
            string? dateFilterType = "Inline",
            int pageNumber = 1,
            int pageSize = 50,
            CancellationToken ct = default)
        {
            var viewModel = new InductionHistoryViewModel
            {
                SelectedWerks = selectedWerks,
                SelectedFloorId = selectedFloorId,
                SelectedLineId = selectedLineId,
                FromDate = fromDate,
                ToDate = toDate,
                SearchTerm = searchTerm,
                StatusFilter = statusFilter,
                StyleFilter = styleFilter,
                PoFilter = poFilter,
                DateFilterType = dateFilterType,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            viewModel.AvailableFloors = await _sapData.GetFloorListAsync(selectedWerks ?? "1300", ct);

            if (!string.IsNullOrEmpty(selectedFloorId))
                viewModel.AvailableLines = await _sapData.GetLineListAsync(selectedWerks ?? "1300", selectedFloorId, ct);

            var history = await _sapData.GetInductionHistoryAsync(
                selectedWerks, selectedFloorId, selectedLineId,
                fromDate, toDate, statusFilter, dateFilterType,
                limit: 10000, style: styleFilter, po: poFilter, ct: ct);

            var allInductions = ApplySearch(history.Items, searchTerm);

            viewModel.TotalCount = allInductions.Count;
            viewModel.Inductions = allInductions
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Totals cover the whole filtered result, not just the current page
            ViewData["TotalBundles"] = allInductions.Count;
            ViewData["TotalPcs"] = allInductions.Sum(x => x.Pcs);

            return View(viewModel);
        }

        [HttpGet]
        [Route("cmt-induction/history/export")]
        public async Task<IActionResult> ExportHistory(
            string? selectedWerks,
            string? selectedFloorId,
            string? selectedLineId,
            DateTime? fromDate,
            DateTime? toDate,
            string? searchTerm,
            string? statusFilter,
            string? styleFilter,
            string? poFilter,
            string? dateFilterType = "Inline",
            CancellationToken ct = default)
        {
            var history = await _sapData.GetInductionHistoryAsync(
                selectedWerks, selectedFloorId, selectedLineId,
                fromDate, toDate, statusFilter, dateFilterType,
                style: styleFilter, po: poFilter, ct: ct);

            var data = ApplySearch(history.Items, searchTerm);

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Induction History");

            var headers = new[]
            {
                "S.No#", "Plant", "Floor", "Line", "Bundle #", "Cut Range", "Job Card", "Style", "PO",
                "Pieces", "Status", "Scanned By", "Inline Date Time", "Offline Date Time", "Duration"
            };

            for (int col = 0; col < headers.Length; col++)
                worksheet.Cell(1, col + 1).Value = headers[col];

            var headerRange = worksheet.Range(1, 1, 1, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Font.FontColor = XLColor.DarkGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int row = 2;
            foreach (var item in data)
            {
                var statusText = item.Status switch
                {
                    "O" => "Open",
                    "C" => "Completed",
                    "X" => "Cancelled",
                    _ => item.Status
                };

                var inlineDateTime = item.InlineDated.HasValue
                    ? item.InlineDated.Value.ToString("yyyy-MM-dd HH:mm:ss")
                    : "-";

                var offlineDateTime = item.OfflineDated.HasValue
                    ? item.OfflineDated.Value.ToString("yyyy-MM-dd HH:mm:ss")
                    : "-";

                worksheet.Cell(row, 1).Value = row - 1;
                worksheet.Cell(row, 2).Value = item.Werks;
                worksheet.Cell(row, 3).Value = item.FloorName;
                worksheet.Cell(row, 4).Value = item.LineName;
                worksheet.Cell(row, 5).Value = item.BndId;
                worksheet.Cell(row, 6).Value = item.RngId ?? "-";
                worksheet.Cell(row, 7).Value = item.CjcNo;
                worksheet.Cell(row, 8).Value = item.StyleCode?.Trim() ?? "-";
                worksheet.Cell(row, 9).Value = item.PoNo?.Trim() ?? "-";
                worksheet.Cell(row, 10).Value = item.Pcs;
                worksheet.Cell(row, 11).Value = statusText;
                worksheet.Cell(row, 12).Value = item.ScanBy;
                worksheet.Cell(row, 13).Value = inlineDateTime;
                worksheet.Cell(row, 14).Value = offlineDateTime;
                worksheet.Cell(row, 15).Value = FormatDuration(item.InlineDated, item.OfflineDated);

                worksheet.Cell(row, 10).Style.NumberFormat.Format = "#,##0";   // Pieces

                row++;
            }

            // Totals row
            if (data.Count > 0)
            {
                worksheet.Cell(row, 9).Value = "TOTAL";
                worksheet.Cell(row, 10).Value = data.Sum(x => x.Pcs);
                worksheet.Cell(row, 10).Style.NumberFormat.Format = "#,##0";
                var totalRange = worksheet.Range(row, 1, row, headers.Length);
                totalRange.Style.Font.Bold = true;
                totalRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            }

            for (int col = 1; col <= headers.Length; col++)
            {
                worksheet.Column(col).AdjustToContents();
                if (worksheet.Column(col).Width < 12)
                    worksheet.Column(col).Width = 12;
            }

            worksheet.SheetView.FreezeRows(1);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            return File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Induction_History_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }

        // Optional: streaming endpoint for large datasets
        [HttpGet]
        [Route("cmt-induction/refresh-stream")]
        public IAsyncEnumerable<ScannedBundleItem> RefreshDataStream(
            string werks, string floorId, string lineId, CancellationToken cancellationToken)
        {
            return _sapData.GetScannedBundlesStreamAsync(werks, floorId, lineId, 100, cancellationToken);
        }

        [HttpGet]
        [Route("cmt-induction/stats")]
        public async Task<IActionResult> GetStats(string werks, string floorId, string lineId, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(werks) || string.IsNullOrEmpty(floorId) || string.IsNullOrEmpty(lineId))
                return BadRequest("Missing required parameters");

            // Default limit is 10000: accurate totals, not the grid's 100-row cap
            var summary = await _sapData.GetScannedBundlesAsync(werks, floorId, lineId, ct: ct);

            return Json(new
            {
                totalBundles = summary.TotalBundles,
                totalPieces = summary.TotalPcs,
                bySize = summary.BySize
            });
        }
    }
}