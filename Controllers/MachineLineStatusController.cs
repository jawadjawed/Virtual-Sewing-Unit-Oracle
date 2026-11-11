//// Controllers/MachineLineStatusController.cs
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using System;
//using System.Threading.Tasks;
//using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers
//{
//    [Authorize(Roles = "Admin,Scanner")]
//    public class MachineLineStatusController : Controller
//    {
//        private readonly IMachineLineStatusService _service;

//        public MachineLineStatusController(IMachineLineStatusService service)
//        {
//            _service = service ?? throw new ArgumentNullException(nameof(service));
//        }

//        // GET /MachineLineStatus
//        // Renders the dashboard shell; data is loaded client-side via GetLineSummary.
//        public IActionResult Index()
//        {
//            return View();
//        }

//        // GET /MachineLineStatus/GetLineSummary
//        [HttpGet]
//        public async Task<IActionResult> GetLineSummary()
//        {
//            var data = await _service.GetLineSummaryAsync();
//            return Json(data);
//        }

//        // GET /MachineLineStatus/GetMachineDetails?lineId=101
//        //[HttpGet]
//        //public async Task<IActionResult> GetMachineDetails(string? lineId = null)
//        //{
//        //    var data = await _service.GetMachineDetailsAsync(lineId);
//        //    return Json(data);
//        //}
//        // GET /MachineLineStatus/GetMachineDetails?lineId=101&status=RUNNING
//        [HttpGet]
//        public async Task<IActionResult> GetMachineDetails(string? lineId = null, string? status = null)
//        {
//            try
//            {
//                var data = await _service.GetMachineDetailsAsync(lineId, status);
//                return Json(data);
//            }
//            catch (Exception ex)
//            {
//                return StatusCode(500, new { message = ex.Message });
//            }
//        }
//    }
//}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin,Scanner")]
    public class MachineLineStatusController : Controller
    {
        //private readonly IMachineLineStatusService _service;
        //private readonly ILogger<MachineLineStatusController> _logger;

        //public MachineLineStatusController(IMachineLineStatusService service, ILogger<MachineLineStatusController> logger)
        //{
        //    _service = service ?? throw new ArgumentNullException(nameof(service));
        //    _logger = logger;
        //}
        private readonly IMachineLineStatusService _service;
        private readonly ILogger<MachineLineStatusController> _logger;
        private readonly IMachineLineStatusReportService _reportService;
        public MachineLineStatusController(IMachineLineStatusService service, ILogger<MachineLineStatusController> logger, IMachineLineStatusReportService reportService)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _logger = logger;
            _reportService = reportService;
        }
        // GET /MachineLineStatus
        public IActionResult Index()
        {
            return View();
        }

        //// GET /MachineLineStatus/GetLineSummary
        //[HttpGet]
        //public async Task<IActionResult> GetLineSummary()
        //{
        //    var data = await _service.GetLineSummaryAsync();

        //    var empId = User.FindFirst("EmpId")?.Value;
        //    if (EmployeeLineAccessHelper.TryGetRestrictedLineNumber(empId, out var lineNumber))
        //    {
        //        var restrictedLineName = $"Line {lineNumber}";
        //        data = data
        //            .Where(l => string.Equals(l.LineName?.Trim(), restrictedLineName, StringComparison.OrdinalIgnoreCase))
        //            .ToList();

        //        if (!data.Any())
        //            _logger.LogWarning("No matching line found for {LineName} (EmpId {EmpId})", restrictedLineName, empId);
        //    }

        //    return Json(data);
        //}

        //// GET /MachineLineStatus/GetMachineDetails?lineId=101&status=RUNNING
        //[HttpGet]
        //public async Task<IActionResult> GetMachineDetails(string? lineId = null, string? status = null)
        //{
        //    try
        //    {
        //        var empId = User.FindFirst("EmpId")?.Value;

        //        if (EmployeeLineAccessHelper.TryGetRestrictedLineNumber(empId, out var lineNumber))
        //        {
        //            var restrictedLineName = $"Line {lineNumber}";

        //            // Resolve the restricted employee's actual LineId from the summary
        //            // (source of truth for LineName <-> LineId pairing) — never trust the client's lineId.
        //            var summary = await _service.GetLineSummaryAsync();
        //            var restrictedLine = summary.FirstOrDefault(l =>
        //                string.Equals(l.LineName?.Trim(), restrictedLineName, StringComparison.OrdinalIgnoreCase));

        //            if (restrictedLine == null)
        //            {
        //                _logger.LogWarning("No matching line found for {LineName} (EmpId {EmpId})", restrictedLineName, empId);
        //                return NotFound();
        //            }

        //            // Force override — ignore whatever the client sent, regardless of intent
        //            lineId = restrictedLine.LineId;
        //        }

        //        var data = await _service.GetMachineDetailsAsync(lineId, status);
        //        return Json(data);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error fetching machine details");
        //        return StatusCode(500, new { message = ex.Message });
        //    }
        //}

        [HttpGet]
        public async Task<IActionResult> GetLineSummary()
        {
            var data = await _service.GetLineSummaryAsync();

            var empId = User.FindFirst("EmpId")?.Value;
            if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(empId, out var restrictedNames))
            {
                data = data
                    .Where(l => restrictedNames.Contains(l.LineName?.Trim() ?? ""))
                    .ToList();

                if (!data.Any())
                    _logger.LogWarning("No matching lines found for EmpId {EmpId}", empId);
            }

            return Json(data);
        }

        [HttpGet]
        //public async Task<IActionResult> GetMachineDetails(string? lineId = null, string? status = null)
        //{
        //    try
        //    {
        //        var empId = User.FindFirst("EmpId")?.Value;

        //        if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(empId, out var restrictedNames))
        //        {
        //            var summary = await _service.GetLineSummaryAsync();
        //            var restrictedLines = summary
        //                .Where(l => restrictedNames.Contains(l.LineName?.Trim() ?? ""))
        //                .ToList();

        //            if (!restrictedLines.Any())
        //            {
        //                _logger.LogWarning("No matching lines found for EmpId {EmpId}", empId);
        //                return NotFound();
        //            }

        //            // Force override — ignore whatever the client sent, regardless of intent
        //            lineId = string.Join(",", restrictedLines.Select(l => l.LineId));
        //        }

        //        var data = await _service.GetMachineDetailsAsync(lineId, status);
        //        return Json(data);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error fetching machine details");
        //        return StatusCode(500, new { message = ex.Message });
        //    }
        //}

        [HttpGet]
        public async Task<IActionResult> GetMachineDetails(
    string? lineId = null,
    string? status = null)
        {
            try
            {
                var empId = User.FindFirst("EmpId")?.Value;

                if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(
                    empId, out var restrictedNames))
                {
                    if (string.IsNullOrWhiteSpace(lineId))
                        return BadRequest(new { message = "Line is required." });

                    var summary = (await _service.GetLineSummaryAsync()).ToList();

                    var selectedLine = summary.FirstOrDefault(l =>
                        string.Equals(
                            l.LineId?.Trim(),
                            lineId.Trim(),
                            StringComparison.OrdinalIgnoreCase));

                    if (selectedLine == null)
                        return NotFound();

                    bool hasAccess = restrictedNames.Any(name =>
                        string.Equals(
                            name?.Trim(),
                            selectedLine.LineName?.Trim(),
                            StringComparison.OrdinalIgnoreCase));

                    if (!hasAccess)
                        return Forbid();

                    lineId = selectedLine.LineId;
                }

                var data = await _service.GetMachineDetailsAsync(lineId, status);

                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching machine details");

                return StatusCode(500, new
                {
                    message = "Error fetching machine details."
                });
            }
        }


        [HttpGet]
        public async Task<IActionResult> PrintLineStatusPdf(
            [FromQuery] string lineId,
            [FromQuery] string status)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(lineId) ||
                    string.IsNullOrWhiteSpace(status))
                {
                    return BadRequest(new
                    {
                        message = "Line and status are required."
                    });
                }

                // Sirf valid machine statuses allow honge
                var allowedStatuses = new[] { "RUNNING", "INACTIVE", "CLOSED" };

                if (!allowedStatuses.Contains(status.Trim().ToUpperInvariant()))
                {
                    return BadRequest(new
                    {
                        message = "Invalid machine status."
                    });
                }

                status = status.Trim().ToUpperInvariant();

                // Available lines fetch karo
                var summary = (await _service.GetLineSummaryAsync()).ToList();

                // Selected LineId ko actual LineName se match karo
                var selectedLine = summary.FirstOrDefault(l =>
                    string.Equals(
                        l.LineId?.Trim(),
                        lineId.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                if (selectedLine == null)
                {
                    return NotFound(new { message = "Selected line not found." });
                }

                // Employee ki line access validate karo
                var empId = User.FindFirst("EmpId")?.Value;

                if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(
                    empId, out var restrictedNames))
                {
                    bool hasAccess = restrictedNames.Any(name =>
                        string.Equals(
                            name?.Trim(),
                            selectedLine.LineName?.Trim(),
                            StringComparison.OrdinalIgnoreCase));

                    if (!hasAccess)
                    {
                        return Forbid();
                    }
                }

                // Selected line aur selected status ka data
                var data = (await _service.GetMachineDetailsAsync(
                    selectedLine.LineId,
                    status)).ToList();

                if (!data.Any())
                {
                    return NotFound(new
                    {
                        message = "No machines found for this line and status."
                    });
                }

                // FastReport PDF generate karo
                var pdf = _reportService.GeneratePdf(
                    data,
                    selectedLine.LineName,
                    status);

                return File(
                    pdf,
                    "application/pdf",
                    $"MachineLineStatus_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating Machine Line Status PDF");

                return StatusCode(500, new
                {
                    message = "Error generating PDF report."
                });
            }
        }

    }
}