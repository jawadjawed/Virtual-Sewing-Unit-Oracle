//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
//using Virtual_Sweing_Unit_Web_Based.Services;
//using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
//{


//    [ApiController]
//    [Route("api/linemonitor")]
//    [Authorize(Roles = "Admin,Operations")]
//    public class LineMonitorApiController : ControllerBase
//    {
//        private readonly ILineMonitorReportService _reportService;
//        public LineMonitorApiController(
//        ILineMonitorService service,
//        ILogger<LineMonitorApiController> logger,
//        IEmployeeImageService employeeImageService,
//        ILineMonitorReportService reportService)
//        {
//            _service = service;
//            _logger = logger;
//            _employeeImageService = employeeImageService;
//            _reportService = reportService;
//        }
//        private readonly ILineMonitorService _service;
//        private readonly ILogger<LineMonitorApiController> _logger;
//        private readonly IEmployeeImageService _employeeImageService;




//        [HttpGet("employee-image/{empId}")]
//        [ResponseCache(Duration = 3600)] // browser-level cache too
//        public async Task<IActionResult> GetEmployeeImage(string empId)
//        {
//            var bytes = await _employeeImageService.GetEmployeeImageBytesAsync(empId);

//            if (bytes == null || bytes.Length == 0)
//            {
//                // Fall back to your existing local default avatar
//                return PhysicalFile(
//                    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "default-avatar.png"),
//                    "image/png");
//            }

//            return File(bytes, "image/jpeg");
//        }

//        [HttpGet("print-report")]
//        public async Task<IActionResult> GetPrintReport([FromQuery] string lineName = null, [FromQuery] string search = null)
//        {
//            try
//            {
//                var data = await _service.GetProductionStatusAsync();
//                var lines = data.Lines;

//                if (!string.IsNullOrEmpty(lineName))
//                    lines = lines.Where(l => l.LineName == lineName).ToList();

//                if (!string.IsNullOrEmpty(search))
//                    lines = lines.Where(l =>
//                            l.LineName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
//                            l.Machines.Any(m =>
//                                (m.EmpId ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
//                                (m.MachineTagNo ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)))
//                        .ToList();

//                if (!lines.Any())
//                    return NotFound(new { message = "No machines match the current filter." });

//                var pdf = _reportService.GeneratePdf(lines, lineName);
//                return File(pdf, "application/pdf", $"LineMonitor_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "ERROR generating print report");
//                return StatusCode(500, new { message = ex.Message });
//            }
//        }

//        [HttpGet("production-status")]
//        public async Task<IActionResult> GetProductionStatus()
//        {
//            try
//            {
//                _logger.LogInformation("Fetching production status...");
//                var data = await _service.GetProductionStatusAsync();
//                _logger.LogInformation("Successfully fetched {LineCount} lines", data?.Lines?.Count ?? 0);
//                return Ok(data);
//            }
//            catch (Exception ex)
//            {
//                // Log full exception details
//                _logger.LogError(ex, "ERROR in GetProductionStatus: {Message}", ex.Message);

//                // Return detailed error for debugging
//                return StatusCode(500, new
//                {
//                    message = ex.Message,
//                    stackTrace = ex.StackTrace,
//                    innerException = ex.InnerException?.Message,
//                    type = ex.GetType().Name
//                });
//            }
//        }
//    }
//}


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [ApiController]
    [Route("api/linemonitor")]
    [Authorize(Roles = "Admin,Operations")]
    public class LineMonitorApiController : ControllerBase
    {
        private readonly ILineMonitorReportService _reportService;
        public LineMonitorApiController(
        ILineMonitorService service,
        ILogger<LineMonitorApiController> logger,
        IEmployeeImageService employeeImageService,
        ILineMonitorReportService reportService)
        {
            _service = service;
            _logger = logger;
            _employeeImageService = employeeImageService;
            _reportService = reportService;
        }
        private readonly ILineMonitorService _service;
        private readonly ILogger<LineMonitorApiController> _logger;
        private readonly IEmployeeImageService _employeeImageService;

        [HttpGet("employee-image/{empId}")]
        [ResponseCache(Duration = 3600)] // browser-level cache too
        public async Task<IActionResult> GetEmployeeImage(string empId)
        {
            var bytes = await _employeeImageService.GetEmployeeImageBytesAsync(empId);

            if (bytes == null || bytes.Length == 0)
            {
                // Fall back to your existing local default avatar
                return PhysicalFile(
                    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "default-avatar.png"),
                    "image/png");
            }

            return File(bytes, "image/jpeg");
        }

        //[HttpGet("print-report")]
        //public async Task<IActionResult> GetPrintReport([FromQuery] string lineName = null, [FromQuery] string search = null)
        //{
        //    try
        //    {
        //        var empId = User.FindFirst("EmpId")?.Value;

        //        if (EmployeeLineAccessHelper.TryGetRestrictedLineNumber(empId, out var lineNumber))
        //        {
        //            // Force override — ignore whatever the client sent, regardless of intent
        //            lineName = $"Line {lineNumber}";
        //        }

        //        var data = await _service.GetProductionStatusAsync();
        //        var lines = data.Lines;

        //        if (!string.IsNullOrEmpty(lineName))
        //            lines = lines.Where(l => string.Equals(l.LineName?.Trim(), lineName.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        //        if (!string.IsNullOrEmpty(search))
        //            lines = lines.Where(l =>
        //                    l.LineName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
        //                    l.Machines.Any(m =>
        //                        (m.EmpId ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
        //                        (m.MachineTagNo ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)))
        //                .ToList();

        //        if (!lines.Any())
        //            return NotFound(new { message = "No machines match the current filter." });

        //        var pdf = _reportService.GeneratePdf(lines, lineName);
        //        return File(pdf, "application/pdf", $"LineMonitor_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "ERROR generating print report");
        //        return StatusCode(500, new { message = ex.Message });
        //    }
        //}

        //[HttpGet("production-status")]
        //public async Task<IActionResult> GetProductionStatus()
        //{
        //    try
        //    {
        //        _logger.LogInformation("Fetching production status...");
        //        var data = await _service.GetProductionStatusAsync();
        //        _logger.LogInformation("Successfully fetched {LineCount} lines", data?.Lines?.Count ?? 0);

        //        var empId = User.FindFirst("EmpId")?.Value;

        //        if (EmployeeLineAccessHelper.TryGetRestrictedLineNumber(empId, out var lineNumber))
        //        {
        //            var restrictedLineName = $"Line {lineNumber}";

        //            data.Lines = data.Lines
        //                .Where(l => string.Equals(l.LineName?.Trim(), restrictedLineName, StringComparison.OrdinalIgnoreCase))
        //                .ToList();

        //            if (!data.Lines.Any())
        //                _logger.LogWarning("No matching line found for {LineName} (EmpId {EmpId})", restrictedLineName, empId);

        //            // Recompute the summary stats to match the filtered set
        //            data.TotalMachines = data.Lines.Sum(l => l.Machines.Count);
        //            data.ActiveMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "ACTIVE"));
        //            data.RunningMachines = data.ActiveMachines;
        //            data.ClosedMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "COMPLETED"));
        //        }

        //        return Ok(data);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "ERROR in GetProductionStatus: {Message}", ex.Message);

        //        return StatusCode(500, new
        //        {
        //            message = ex.Message,
        //            stackTrace = ex.StackTrace,
        //            innerException = ex.InnerException?.Message,
        //            type = ex.GetType().Name
        //        });
        //    }
        //}

        [HttpGet("print-report")]
        public async Task<IActionResult> GetPrintReport([FromQuery] string lineName = null, [FromQuery] string search = null)
        {
            try
            {
                var empId = User.FindFirst("EmpId")?.Value;

                if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(empId, out var restrictedNames))
                {
                    var data0 = await _service.GetProductionStatusAsync();
                    var lines0 = data0.Lines.Where(l => restrictedNames.Contains(l.LineName?.Trim() ?? "")).ToList();

                    if (!string.IsNullOrEmpty(lineName))
                        lines0 = lines0.Where(l => string.Equals(l.LineName?.Trim(), lineName.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

                    if (!string.IsNullOrEmpty(search))
                        lines0 = lines0.Where(l =>
                                l.LineName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                l.Machines.Any(m =>
                                    (m.EmpId ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                    (m.MachineTagNo ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)))
                            .ToList();

                    if (!lines0.Any())
                        return NotFound(new { message = "No machines match the current filter." });

                    var pdf0 = _reportService.GeneratePdf(lines0, lineName);
                    return File(pdf0, "application/pdf", $"LineMonitor_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
                }

                var data = await _service.GetProductionStatusAsync();
                var lines = data.Lines;

                if (!string.IsNullOrEmpty(lineName))
                    lines = lines.Where(l => l.LineName == lineName).ToList();

                if (!string.IsNullOrEmpty(search))
                    lines = lines.Where(l =>
                            l.LineName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                            l.Machines.Any(m =>
                                (m.EmpId ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                (m.MachineTagNo ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                if (!lines.Any())
                    return NotFound(new { message = "No machines match the current filter." });

                var pdf = _reportService.GeneratePdf(lines, lineName);
                return File(pdf, "application/pdf", $"LineMonitor_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ERROR generating print report");
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("production-status")]
        public async Task<IActionResult> GetProductionStatus()
        {
            try
            {
                _logger.LogInformation("Fetching production status...");
                var data = await _service.GetProductionStatusAsync();
                _logger.LogInformation("Successfully fetched {LineCount} lines", data?.Lines?.Count ?? 0);

                var empId = User.FindFirst("EmpId")?.Value;

                if (EmployeeLineAccessHelper.TryGetRestrictedLineNames(empId, out var restrictedNames))
                {
                    data.Lines = data.Lines
                        .Where(l => restrictedNames.Contains(l.LineName?.Trim() ?? ""))
                        .ToList();

                    if (!data.Lines.Any())
                        _logger.LogWarning("No matching lines found for EmpId {EmpId}", empId);

                    data.TotalMachines = data.Lines.Sum(l => l.Machines.Count);
                    data.ActiveMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "ACTIVE"));
                    data.RunningMachines = data.ActiveMachines;
                    data.ClosedMachines = data.Lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "COMPLETED"));
                }

                return Ok(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ERROR in GetProductionStatus: {Message}", ex.Message);

                return StatusCode(500, new
                {
                    message = ex.Message,
                    stackTrace = ex.StackTrace,
                    innerException = ex.InnerException?.Message,
                    type = ex.GetType().Name
                });
            }
        }
    }
}