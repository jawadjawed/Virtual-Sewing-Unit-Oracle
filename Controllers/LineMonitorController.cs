//// Controllers/LineMonitorController.cs
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
//using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers
//{

//    [Route("linemonitor")]
//    [Authorize(Roles = "Admin, Operations")]
//    public class LineMonitorController : Controller
//    {
//        private readonly ILineMonitorService _service;
//        private readonly ILogger<LineMonitorController> _logger;

//        public LineMonitorController(ILineMonitorService service, ILogger<LineMonitorController> logger)
//        {
//            _service = service;
//            _logger = logger;
//        }

//        // GET: /linemonitor
//        [HttpGet]  // This now maps to /linemonitor
//        public IActionResult Index()
//        {
//            return View();
//        }
//        // Add to LineMonitorController.cs
//        [HttpGet("production-status")]
//        public async Task<ActionResult<LineMonitorResponseDto>> GetProductionStatus()
//        {
//            try
//            {
//                var data = await _service.GetProductionStatusAsync();

//                // Debug: Check if data is null
//                if (data == null)
//                {
//                    _logger.LogError("Service returned null data");
//                    return StatusCode(500, new { message = "Service returned null" });
//                }

//                if (data.Lines == null)
//                {
//                    _logger.LogError("Service returned null Lines list");
//                    return StatusCode(500, new { message = "Lines list is null" });
//                }

//                return Ok(data);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error fetching production status: {Message}", ex.Message);
//                // Return full error details for debugging
//                return StatusCode(500, new
//                {
//                    message = ex.Message,
//                    stackTrace = ex.StackTrace,
//                    innerException = ex.InnerException?.Message
//                });
//            }
//        }
//        // GET: /linemonitor/linespartial?page=0
//        [HttpGet("linespartial")]  // This maps to /linemonitor/linespartial
//        public async Task<IActionResult> GetLinesPartial([FromQuery] int page = 0)
//        {
//            try
//            {
//                const int linesPerPage = 3;
//                var lines = await _service.GetPaginatedLinesAsync(page, linesPerPage);
//                var totalLines = await _service.GetTotalLinesCountAsync();

//                ViewBag.CurrentPage = page;
//                ViewBag.TotalPages = (int)Math.Ceiling((double)totalLines / linesPerPage);
//                ViewBag.TotalLines = totalLines;

//                return PartialView("_LinesPartial", lines);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error loading lines partial for page {Page}", page);
//                return PartialView("_ErrorPartial", "Failed to load lines data");
//            }
//        }
//    }
//}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Route("linemonitor")]
    [Authorize(Roles = "Admin, Operations")]
    public class LineMonitorController : Controller
    {
        private readonly ILineMonitorService _service;
        private readonly ILogger<LineMonitorController> _logger;

        public LineMonitorController(ILineMonitorService service, ILogger<LineMonitorController> logger)
        {
            _service = service;
            _logger = logger;
        }

        // GET: /linemonitor
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        //[HttpGet("production-status")]
        //public async Task<ActionResult<LineMonitorResponseDto>> GetProductionStatus()
        //{
        //    try
        //    {
        //        var data = await _service.GetProductionStatusAsync();

        //        if (data == null)
        //        {
        //            _logger.LogError("Service returned null data");
        //            return StatusCode(500, new { message = "Service returned null" });
        //        }

        //        if (data.Lines == null)
        //        {
        //            _logger.LogError("Service returned null Lines list");
        //            return StatusCode(500, new { message = "Lines list is null" });
        //        }

        //        var empId = User.FindFirst("EmpId")?.Value;

        //        if (EmployeeLineAccessHelper.TryGetRestrictedLineNumber(empId, out var lineNumber))
        //        {
        //            var restrictedLineName = $"Line {lineNumber}";

        //            data.Lines = data.Lines
        //                .Where(l => string.Equals(l.LineName?.Trim(), restrictedLineName, StringComparison.OrdinalIgnoreCase))
        //                .ToList();

        //            data.TotalMachines = data.Lines.Sum(l => l.Machines.Count);
        //            data.ActiveMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "ACTIVE"));
        //            data.RunningMachines = data.ActiveMachines;
        //            data.ClosedMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "COMPLETED"));
        //        }

        //        return Ok(data);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error fetching production status: {Message}", ex.Message);
        //        return StatusCode(500, new
        //        {
        //            message = ex.Message,
        //            stackTrace = ex.StackTrace,
        //            innerException = ex.InnerException?.Message
        //        });
        //    }
        //}

        //// GET: /linemonitor/linespartial?page=0
        //[HttpGet("linespartial")]
        //public async Task<IActionResult> GetLinesPartial([FromQuery] int page = 0)
        //{
        //    try
        //    {
        //        const int linesPerPage = 3;
        //        var empId = User.FindFirst("EmpId")?.Value;

        //        List<LineDto> lines;
        //        int totalLines;

        //        if (EmployeeLineAccessHelper.TryGetRestrictedLineNumber(empId, out var lineNumber))
        //        {
        //            var restrictedLineName = $"Line {lineNumber}";
        //            var allLines = await _service.GetPaginatedLinesAsync(0, int.MaxValue); // fetch all, then filter
        //            var restricted = allLines
        //                .Where(l => string.Equals(l.LineName?.Trim(), restrictedLineName, StringComparison.OrdinalIgnoreCase))
        //                .ToList();

        //            totalLines = restricted.Count;
        //            lines = restricted.Skip(page * linesPerPage).Take(linesPerPage).ToList();
        //        }
        //        else
        //        {
        //            lines = await _service.GetPaginatedLinesAsync(page, linesPerPage);
        //            totalLines = await _service.GetTotalLinesCountAsync();
        //        }

        //        ViewBag.CurrentPage = page;
        //        ViewBag.TotalPages = (int)Math.Ceiling((double)totalLines / linesPerPage);
        //        ViewBag.TotalLines = totalLines;

        //        return PartialView("_LinesPartial", lines);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error loading lines partial for page {Page}", page);
        //        return PartialView("_ErrorPartial", "Failed to load lines data");
        //    }
        //}


        [HttpGet("production-status")]
        public async Task<ActionResult<LineMonitorResponseDto>> GetProductionStatus()
        {
            try
            {
                var data = await _service.GetProductionStatusAsync();

                if (data == null)
                {
                    _logger.LogError("Service returned null data");
                    return StatusCode(500, new { message = "Service returned null" });
                }

                if (data.Lines == null)
                {
                    _logger.LogError("Service returned null Lines list");
                    return StatusCode(500, new { message = "Lines list is null" });
                }

                var empId = User.FindFirst("EmpId")?.Value;

                if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(empId, out var restrictedNames))
                {
                    data.Lines = data.Lines
                        .Where(l => restrictedNames.Contains(l.LineName?.Trim() ?? ""))
                        .ToList();

                    data.TotalMachines = data.Lines.Sum(l => l.Machines.Count);
                    data.ActiveMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "ACTIVE"));
                    data.RunningMachines = data.ActiveMachines;
                    data.ClosedMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "COMPLETED"));
                }

                return Ok(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching production status: {Message}", ex.Message);
                return StatusCode(500, new
                {
                    message = ex.Message,
                    stackTrace = ex.StackTrace,
                    innerException = ex.InnerException?.Message
                });
            }
        }

        [HttpGet("linespartial")]
        public async Task<IActionResult> GetLinesPartial([FromQuery] int page = 0)
        {
            try
            {
                const int linesPerPage = 3;
                var empId = User.FindFirst("EmpId")?.Value;

                List<LineDto> lines;
                int totalLines;

                if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(empId, out var restrictedNames))
                {
                    var allLines = await _service.GetPaginatedLinesAsync(0, int.MaxValue);
                    var restricted = allLines
                        .Where(l => restrictedNames.Contains(l.LineName?.Trim() ?? ""))
                        .ToList();

                    totalLines = restricted.Count;
                    lines = restricted.Skip(page * linesPerPage).Take(linesPerPage).ToList();
                }
                else
                {
                    lines = await _service.GetPaginatedLinesAsync(page, linesPerPage);
                    totalLines = await _service.GetTotalLinesCountAsync();
                }

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalLines / linesPerPage);
                ViewBag.TotalLines = totalLines;

                return PartialView("_LinesPartial", lines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading lines partial for page {Page}", page);
                return PartialView("_ErrorPartial", "Failed to load lines data");
            }
        }
    }
}