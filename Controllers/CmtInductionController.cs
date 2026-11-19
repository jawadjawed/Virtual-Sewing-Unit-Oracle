//// Controllers/CmtInductionController.cs
//using ClosedXML.Excel;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Authorization;
//using Virtual_Sweing_Unit_Web_Based.Data.Sap;
//using Virtual_Sweing_Unit_Web_Based.Services.Cmt;
//using Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers
//{
//    [Authorize(Roles="Admin,Inline")]
//    public class CmtInductionController : Controller
//    {
//        private readonly CmtInductionService _cmtService;
//        private readonly SapHanaDataAccess _sapData;
//        private readonly ILogger<CmtInductionController> _logger;
//        // Add inside CmtInductionController
//        private string CurrentUser
//        {
//            get
//            {
//                var name = User?.Identity?.Name;
//                if (string.IsNullOrWhiteSpace(name)) return null;
//                var idx = name.LastIndexOf('\\');
//                return (idx >= 0 ? name[(idx + 1)..] : name).Trim();
//            }
//        }
//        public CmtInductionController(
//            CmtInductionService cmtService,
//            SapHanaDataAccess sapData,
//            ILogger<CmtInductionController> logger)
//        {
//            _cmtService = cmtService;
//            _sapData = sapData;
//            _logger = logger;
//        }

//        [HttpGet]
//        [Route("cmt-induction")]

//        public async Task<IActionResult> Index(string werks = "1300", string floorId = "", string lineId = "")
//        {
//            try
//            {
//                var username = User?.Identity?.Name ?? "SYSTEM";
//                var model = await _cmtService.GetInductionViewModelAsync(werks, floorId, lineId, CurrentUser);

//                return View(model);
//            }
//            catch (Exception ex)
//            {
//                return Content(ex.ToString()); // 👈 THIS WILL SHOW REAL ERROR
//            }
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        [Route("cmt-induction")]
//        public async Task<IActionResult> Index(InductionViewModel model)
//        {
//            if (!ModelState.IsValid)
//            {
//                model = await _cmtService.GetInductionViewModelAsync(model.Werks, model.FloorId, model.LineId, CurrentUser);

//                return View(model);
//            }

//            var result = await _cmtService.ProcessInductionAsync(model, CurrentUser);


//            TempData["Message"] = result.Message;
//            TempData["MessageType"] = result.Success ? "success" : "error";

//            return RedirectToAction(nameof(Index), new
//            {
//                werks = model.Werks,
//                floorId = model.FloorId,
//                lineId = model.LineId
//            });
//        }

//        [HttpPost]
//        [Route("cmt-induction/scan")]
//        [HasPermission("Inline", "Insert")]
//        public async Task<IActionResult> ScanBundle([FromBody] BundleScanRequest request)
//        {
//            var result = await _cmtService.ScanAndInductAsync(request, CurrentUser);
//            return Json(result);
//        }

//        [HttpGet]
//        [Route("cmt-induction/lines")]
//        public async Task<IActionResult> GetLines(string werks, string floorId)
//        {
//            var lines = await _sapData.GetLineListAsync(werks, floorId);
//            return Json(lines);
//        }

//        [HttpGet]
//        [Route("cmt-induction/refresh")]
//        public async Task<IActionResult> RefreshData(string werks, string floorId, string lineId)
//        {
//            _logger.LogInformation("RefreshData called with: Werks={Werks}, FloorId={FloorId}, LineId={LineId}",
//                werks, floorId, lineId);

//            if (string.IsNullOrEmpty(werks) || string.IsNullOrEmpty(floorId) || string.IsNullOrEmpty(lineId))
//            {
//                return BadRequest("Missing required parameters");
//            }

//            var data = await _sapData.GetTargetDataAsync(werks, floorId, lineId, limit: 100);
//            _logger.LogInformation("Retrieved {Count} records", data.Count);

//            return PartialView("_TargetGrid", data);
//        }




//        //    [HttpGet]
//        //    [Route("cmt-induction/history/print")]
//        //    public async Task<IActionResult> PrintHistory(
//        //string? selectedWerks,
//        //string? selectedFloorId,
//        //string? selectedLineId,
//        //DateTime? fromDate,
//        //DateTime? toDate,
//        //string? searchTerm,
//        //string? statusFilter)
//        //    {
//        //        // Fetch all records matching filters (no pagination)
//        //        var allData = await _sapData.GetInductionHistoryAsync(
//        //            selectedWerks, selectedFloorId, selectedLineId,
//        //            fromDate, toDate, statusFilter,
//        //            limit: 100000);  // large enough to cover all

//        //        // Apply the same client‑side search
//        //        if (!string.IsNullOrWhiteSpace(searchTerm))
//        //        {
//        //            searchTerm = searchTerm.ToLower();
//        //            allData = allData.Where(x =>
//        //                x.BndId.ToString().Contains(searchTerm) ||
//        //                (x.CjcNo?.ToLower().Contains(searchTerm) ?? false) ||
//        //                (x.Maktx?.ToLower().Contains(searchTerm) ?? false) ||
//        //                (x.Pmatn?.ToLower().Contains(searchTerm) ?? false)
//        //            ).ToList();
//        //        }

//        //        var model = new InductionHistoryViewModel
//        //        {
//        //            Inductions = allData,
//        //            SelectedWerks = selectedWerks,
//        //            SelectedFloorId = selectedFloorId,
//        //            // … optional: include stats if you want them on the printout
//        //        };

//        //        return PartialView("_PrintHistoryPartial", model);
//        //    }
//        [HttpGet]
//        [Route("cmt-induction/history/print")]
//        public async Task<IActionResult> PrintHistory(
//        string? selectedWerks,
//        string? selectedFloorId,
//        string? selectedLineId,
//        DateTime? fromDate,
//        DateTime? toDate,
//        string? searchTerm,
//        string? statusFilter,
//        string? dateFilterType = "Inline")   // NEW
//        {
//            var allData = await _sapData.GetInductionHistoryAsync(
//                selectedWerks, selectedFloorId, selectedLineId,
//                fromDate, toDate, statusFilter,
//                dateFilterType,     // NEW
//                limit: 100000);

//            if (!string.IsNullOrWhiteSpace(searchTerm))
//            {
//                searchTerm = searchTerm.ToLower();
//                allData = allData.Where(x =>
//                    x.BndId.ToString().Contains(searchTerm) ||
//                    (x.CjcNo?.ToLower().Contains(searchTerm) ?? false) ||
//                    (x.Maktx?.ToLower().Contains(searchTerm) ?? false) ||
//                    (x.Pmatn?.ToLower().Contains(searchTerm) ?? false)
//                ).ToList();
//            }

//            var model = new InductionHistoryViewModel
//            {
//                Inductions = allData,
//                SelectedWerks = selectedWerks,
//                SelectedFloorId = selectedFloorId,
//            };

//            return PartialView("_PrintHistoryPartial", model);
//        }
//        //[HttpGet]
//        //[Route("cmt-induction/history")]
//        //public async Task<IActionResult> History(
//        //   string? selectedWerks,
//        //   string? selectedFloorId,
//        //   string? selectedLineId,
//        //   DateTime? fromDate,
//        //   DateTime? toDate,
//        //   string? searchTerm,
//        //   string? statusFilter,
//        //   int pageNumber = 1,
//        //   int pageSize = 50)
//        //{
//        //    var viewModel = new InductionHistoryViewModel
//        //    {
//        //        SelectedWerks = selectedWerks,
//        //        SelectedFloorId = selectedFloorId,
//        //        SelectedLineId = selectedLineId,
//        //        FromDate = fromDate,
//        //        ToDate = toDate,
//        //        SearchTerm = searchTerm,
//        //        StatusFilter = statusFilter,
//        //        PageNumber = pageNumber,
//        //        PageSize = pageSize
//        //    };

//        //    // Load dropdown data
//        //    viewModel.AvailableFloors = await _sapData.GetFloorListAsync(selectedWerks ?? "1300");

//        //    if (!string.IsNullOrEmpty(selectedFloorId))
//        //    {
//        //        viewModel.AvailableLines = await _sapData.GetLineListAsync(selectedWerks ?? "1300", selectedFloorId);
//        //    }

//        //    // Build query — fetch ALL matching records first
//        //    var allInductions = await _sapData.GetInductionHistoryAsync(
//        //        selectedWerks,
//        //        selectedFloorId,
//        //        selectedLineId,
//        //        fromDate,
//        //        toDate,
//        //        statusFilter,
//        //        limit: 10000); // Large limit to get all for client-side search + pagination

//        //    // Apply search filter
//        //    if (!string.IsNullOrWhiteSpace(searchTerm))
//        //    {
//        //        searchTerm = searchTerm.ToLower();
//        //        allInductions = allInductions.Where(x =>
//        //            x.BndId.ToString().Contains(searchTerm) ||
//        //            (x.CjcNo?.ToLower().Contains(searchTerm) ?? false) ||
//        //            (x.Maktx?.ToLower().Contains(searchTerm) ?? false) ||
//        //            (x.Pmatn?.ToLower().Contains(searchTerm) ?? false)
//        //        ).ToList();
//        //    }

//        //    viewModel.TotalCount = allInductions.Count;
//        //    viewModel.Inductions = allInductions
//        //        .Skip((pageNumber - 1) * pageSize)
//        //        .Take(pageSize)
//        //        .ToList();

//        //    return View(viewModel);
//        //}


//        [HttpGet]
//        [Route("cmt-induction/history")]
//        public async Task<IActionResult> History(
//   string? selectedWerks,
//   string? selectedFloorId,
//   string? selectedLineId,
//   DateTime? fromDate,
//   DateTime? toDate,
//   string? searchTerm,
//   string? statusFilter,
//   string? dateFilterType = "Inline",   // NEW
//   int pageNumber = 1,
//   int pageSize = 50)
//        {
//            var viewModel = new InductionHistoryViewModel
//            {
//                SelectedWerks = selectedWerks,
//                SelectedFloorId = selectedFloorId,
//                SelectedLineId = selectedLineId,
//                FromDate = fromDate,
//                ToDate = toDate,
//                SearchTerm = searchTerm,
//                StatusFilter = statusFilter,
//                DateFilterType = dateFilterType,   
//                PageNumber = pageNumber,
//                PageSize = pageSize
//            };

//            viewModel.AvailableFloors = await _sapData.GetFloorListAsync(selectedWerks ?? "1300");

//            if (!string.IsNullOrEmpty(selectedFloorId))
//            {
//                viewModel.AvailableLines = await _sapData.GetLineListAsync(selectedWerks ?? "1300", selectedFloorId);
//            }

//            var allInductions = await _sapData.GetInductionHistoryAsync(
//                selectedWerks,
//                selectedFloorId,
//                selectedLineId,
//                fromDate,
//                toDate,
//                statusFilter,
//                dateFilterType,     // NEW
//                limit: 10000);

//            if (!string.IsNullOrWhiteSpace(searchTerm))
//            {
//                searchTerm = searchTerm.ToLower();
//                allInductions = allInductions.Where(x =>
//                    x.BndId.ToString().Contains(searchTerm) ||
//                    (x.CjcNo?.ToLower().Contains(searchTerm) ?? false) ||
//                    (x.Maktx?.ToLower().Contains(searchTerm) ?? false) ||
//                    (x.Pmatn?.ToLower().Contains(searchTerm) ?? false)
//                ).ToList();
//            }

//            viewModel.TotalCount = allInductions.Count;
//            viewModel.Inductions = allInductions
//                .Skip((pageNumber - 1) * pageSize)
//                .Take(pageSize)
//                .ToList();

//            return View(viewModel);
//        }


//        //    [HttpGet]
//        //    [Route("cmt-induction/history/export")]
//        //    public async Task<IActionResult> ExportHistory(
//        //string? selectedWerks,
//        //string? selectedFloorId,
//        //string? selectedLineId,
//        //DateTime? fromDate,
//        //DateTime? toDate,
//        //string? searchTerm,
//        //string? statusFilter)
//        //    {
//        //        var data = await _sapData.GetInductionHistoryAsync(
//        //            selectedWerks, selectedFloorId, selectedLineId, fromDate, toDate, statusFilter);
//        [HttpGet]
//        [Route("cmt-induction/history/export")]
//        public async Task<IActionResult> ExportHistory(
//        string? selectedWerks,
//        string? selectedFloorId,
//        string? selectedLineId,
//        DateTime? fromDate,
//        DateTime? toDate,
//        string? searchTerm,
//        string? statusFilter,
//        string? dateFilterType = "Inline")   // NEW
//        {
//            var data = await _sapData.GetInductionHistoryAsync(
//                selectedWerks, selectedFloorId, selectedLineId, fromDate, toDate, statusFilter,
//                dateFilterType);   // NEW

//            // Apply search filter (same as History action)
//            if (!string.IsNullOrWhiteSpace(searchTerm))
//            {
//                searchTerm = searchTerm.ToLower();
//                data = data.Where(x =>
//                    x.BndId.ToString().Contains(searchTerm) ||
//                    (x.CjcNo?.ToLower().Contains(searchTerm) ?? false) ||
//                    (x.Maktx?.ToLower().Contains(searchTerm) ?? false) ||
//                    (x.Pmatn?.ToLower().Contains(searchTerm) ?? false)
//                ).ToList();
//            }

//            using var workbook = new XLWorkbook();
//            var worksheet = workbook.Worksheets.Add("Induction History");

//            // ✅ Headers — exact match to UI table order (13 columns)
//            var headers = new[]
//            {
//        "S.No#","Plant", "Floor", "Line", "Bundle #", "Cut Range", "Job Card", "Style",
//        "Pieces", "Target", "Status", "Inline Date Time", "Offline Date Time", "Duration"
//    };

//            for (int col = 0; col < headers.Length; col++)
//            {
//                worksheet.Cell(1, col + 1).Value = headers[col];
//            }

//            // Header styling
//            var headerRange = worksheet.Range(1, 1, 1, headers.Length);
//            headerRange.Style.Font.Bold = true;
//            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
//            headerRange.Style.Font.FontColor = XLColor.DarkGray;
//            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

//            int row = 2;
//            //int sno = 0;
//            foreach (var item in data)
//            {
//                // Status text mapping (same as UI)
//                var statusText = item.Status switch
//                {
//                    "O" => "Open",
//                    "C" => "Completed",
//                    "X" => "Cancelled",
//                    _ => item.Status
//                };

//                // Inline Date Time
//                var inlineDateTime = item.InlineDateTime.ToString("yyyy-MM-dd HH:mm:ss");

//                // Offline Date Time
//                var offlineDateTime = item.OfflineDateTime.HasValue
//                    ? item.OfflineDateTime.Value.ToString("yyyy-MM-dd HH:mm:ss")
//                    : "-";

//                // Duration
//                string duration;
//                if (item.Duration.HasValue)
//                {
//                    var d = item.Duration.Value;
//                    if (d.TotalHours < 0)
//                        duration = "Invalid";
//                    else if (d.TotalDays >= 1)
//                        duration = $"{(int)d.TotalDays}d {d.Hours}h {d.Minutes}m";
//                    else
//                        duration = $"{d.Hours}h {d.Minutes}m";
//                }
//                else
//                {
//                    duration = "-";
//                }
//                worksheet.Cell(row, 1).Value = row-1;
//                worksheet.Cell(row, 2).Value = item.Werks;
//                worksheet.Cell(row, 3).Value = item.FloorName;
//                worksheet.Cell(row, 4).Value = item.LineName;
//                worksheet.Cell(row, 5).Value = item.BndId;
//                worksheet.Cell(row, 6).Value = item.RngId ?? "-";
//                worksheet.Cell(row, 7).Value = item.CjcNo;
//                worksheet.Cell(row, 8).Value = item.Maktx ?? "-";
//                worksheet.Cell(row, 9).Value = item.Tpcs;
//                worksheet.Cell(row, 10).Value = item.Shtrg;
//                worksheet.Cell(row, 11).Value = statusText;
//                worksheet.Cell(row, 12).Value = inlineDateTime;
//                worksheet.Cell(row, 13).Value = offlineDateTime;
//                worksheet.Cell(row, 14).Value = duration;

//                // Number formatting
//                worksheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0";      // Pieces
//                worksheet.Cell(row, 9).Style.NumberFormat.Format = "#,##0.0";    // Target

//                row++;
//            }

//            // ✅ Auto-size columns AFTER data is written
//            for (int col = 1; col <= headers.Length; col++)
//            {
//                worksheet.Column(col).AdjustToContents();
//                // Add minimum width so headers don't get squashed
//                if (worksheet.Column(col).Width < 12)
//                    worksheet.Column(col).Width = 12;
//            }

//            // Freeze top row
//            worksheet.SheetView.FreezeRows(1);

//            using var stream = new MemoryStream();
//            workbook.SaveAs(stream);
//            stream.Position = 0;

//            return File(stream.ToArray(),
//                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//                $"Induction_History_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
//        }

//        // Optional: Streaming endpoint for large datasets
//        [HttpGet]
//        [Route("cmt-induction/refresh-stream")]
//        public IAsyncEnumerable<TrgListItem> RefreshDataStream(
//            string werks,
//            string floorId,
//            string lineId,
//            CancellationToken cancellationToken)
//        {
//            return _sapData.GetTargetDataStreamAsync(werks, floorId, lineId, 100, cancellationToken);
//        }

//        [HttpGet]
//        [Route("cmt-induction/stats")]
//        public async Task<IActionResult> GetStats(string werks, string floorId, string lineId)
//        {
//            if (string.IsNullOrEmpty(werks) || string.IsNullOrEmpty(floorId) || string.IsNullOrEmpty(lineId))
//            {
//                return BadRequest("Missing required parameters");
//            }

//            // Default limit is 10000 — accurate totals, not the grid's 100-row cap
//            var allData = await _sapData.GetTargetDataAsync(werks, floorId, lineId);

//            return Json(new
//            {
//                totalBundles = allData.Count,
//                totalPieces = allData.Sum(x => x.Tpcs),
//                avgTarget = allData.Any() ? allData.Average(x => x.Shtrg) : 0
//            });
//        }
//    }
//}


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
        // writing a username into USNAM would put the wrong kind of value in the table.
        private string CurrentEmpId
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
        public async Task<IActionResult> GetLines(string werks, string floorId)
        {
            var lines = await _sapData.GetLineListAsync(werks, floorId);
            return Json(lines);
        }

        [HttpGet]
        [Route("cmt-induction/refresh")]
        public async Task<IActionResult> RefreshData(string werks, string floorId, string lineId)
        {
            _logger.LogInformation("RefreshData called with: Werks={Werks}, FloorId={FloorId}, LineId={LineId}",
                werks, floorId, lineId);

            if (string.IsNullOrEmpty(werks) || string.IsNullOrEmpty(floorId) || string.IsNullOrEmpty(lineId))
                return BadRequest("Missing required parameters");

            var data = await _sapData.GetTargetDataAsync(werks, floorId, lineId, limit: 100);
            _logger.LogInformation("Retrieved {Count} records", data.Count);

            return PartialView("_TargetGrid", data);
        }

        // ===================== HISTORY =====================

        private static List<TrgListItem> ApplySearch(List<TrgListItem> data, string? searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm)) return data;

            searchTerm = searchTerm.ToLower();
            return data.Where(x =>
                x.BndId.ToString().Contains(searchTerm) ||
                (x.CjcNo?.ToLower().Contains(searchTerm) ?? false) ||
                (x.Maktx?.ToLower().Contains(searchTerm) ?? false) ||
                (x.Pmatn?.ToLower().Contains(searchTerm) ?? false)
            ).ToList();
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
            string? dateFilterType = "Inline")
        {
            var allData = await _sapData.GetInductionHistoryAsync(
                selectedWerks, selectedFloorId, selectedLineId,
                fromDate, toDate, statusFilter, dateFilterType, limit: 100000);

            var model = new InductionHistoryViewModel
            {
                Inductions = ApplySearch(allData, searchTerm),
                SelectedWerks = selectedWerks,
                SelectedFloorId = selectedFloorId,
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
            string? dateFilterType = "Inline",
            int pageNumber = 1,
            int pageSize = 50)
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
                DateFilterType = dateFilterType,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            viewModel.AvailableFloors = await _sapData.GetFloorListAsync(selectedWerks ?? "1300");

            if (!string.IsNullOrEmpty(selectedFloorId))
                viewModel.AvailableLines = await _sapData.GetLineListAsync(selectedWerks ?? "1300", selectedFloorId);

            var allInductions = await _sapData.GetInductionHistoryAsync(
                selectedWerks, selectedFloorId, selectedLineId,
                fromDate, toDate, statusFilter, dateFilterType, limit: 10000);

            allInductions = ApplySearch(allInductions, searchTerm);

            viewModel.TotalCount = allInductions.Count;
            viewModel.Inductions = allInductions
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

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
            string? dateFilterType = "Inline")
        {
            var data = await _sapData.GetInductionHistoryAsync(
                selectedWerks, selectedFloorId, selectedLineId, fromDate, toDate, statusFilter, dateFilterType);

            data = ApplySearch(data, searchTerm);

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Induction History");

            var headers = new[]
            {
                "S.No#", "Plant", "Floor", "Line", "Bundle #", "Cut Range", "Job Card", "Style",
                "Pieces", "Target", "Status", "Inline Date Time", "Offline Date Time", "Duration"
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

                var inlineDateTime = item.InlineDateTime.ToString("yyyy-MM-dd HH:mm:ss");

                var offlineDateTime = item.OfflineDateTime.HasValue
                    ? item.OfflineDateTime.Value.ToString("yyyy-MM-dd HH:mm:ss")
                    : "-";

                string duration;
                if (item.Duration.HasValue)
                {
                    var d = item.Duration.Value;
                    if (d.TotalHours < 0) duration = "Invalid";
                    else if (d.TotalDays >= 1) duration = $"{(int)d.TotalDays}d {d.Hours}h {d.Minutes}m";
                    else duration = $"{d.Hours}h {d.Minutes}m";
                }
                else
                {
                    duration = "-";
                }

                worksheet.Cell(row, 1).Value = row - 1;
                worksheet.Cell(row, 2).Value = item.Werks;
                worksheet.Cell(row, 3).Value = item.FloorName;
                worksheet.Cell(row, 4).Value = item.LineName;
                worksheet.Cell(row, 5).Value = item.BndId;
                worksheet.Cell(row, 6).Value = item.RngId ?? "-";
                worksheet.Cell(row, 7).Value = item.CjcNo;
                worksheet.Cell(row, 8).Value = item.Maktx ?? "-";
                worksheet.Cell(row, 9).Value = item.Tpcs;
                worksheet.Cell(row, 10).Value = item.Shtrg;
                worksheet.Cell(row, 11).Value = statusText;
                worksheet.Cell(row, 12).Value = inlineDateTime;
                worksheet.Cell(row, 13).Value = offlineDateTime;
                worksheet.Cell(row, 14).Value = duration;

                worksheet.Cell(row, 9).Style.NumberFormat.Format = "#,##0";      // Pieces
                worksheet.Cell(row, 10).Style.NumberFormat.Format = "#,##0.0";   // Target

                row++;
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
        public IAsyncEnumerable<TrgListItem> RefreshDataStream(
            string werks, string floorId, string lineId, CancellationToken cancellationToken)
        {
            return _sapData.GetTargetDataStreamAsync(werks, floorId, lineId, 100, cancellationToken);
        }

        [HttpGet]
        [Route("cmt-induction/stats")]
        public async Task<IActionResult> GetStats(string werks, string floorId, string lineId)
        {
            if (string.IsNullOrEmpty(werks) || string.IsNullOrEmpty(floorId) || string.IsNullOrEmpty(lineId))
                return BadRequest("Missing required parameters");

            // Default limit is 10000: accurate totals, not the grid's 100-row cap
            var allData = await _sapData.GetTargetDataAsync(werks, floorId, lineId);

            return Json(new
            {
                totalBundles = allData.Count,
                totalPieces = allData.Sum(x => x.Tpcs),
                avgTarget = allData.Any() ? allData.Average(x => x.Shtrg) : 0
            });
        }
    }
}
