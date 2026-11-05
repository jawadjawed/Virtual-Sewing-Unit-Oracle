using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Export;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
   
    [Route("api/efficiency-report")]
    [ApiController]
    [Authorize(Roles = "Admin,Operations, Efficiency")]
    public class EfficiencyReportApiController : ControllerBase
    {
        private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly IEfficiencyReportService _service;
        private readonly IModelService _modelService;               // only used to map restricted "Line N" names to LINE_IDs
        private readonly IEfficiencyExcelExporter _excel;
        private readonly IEfficiencyPdfExporter _pdf;
        private readonly ILogger<EfficiencyReportApiController> _logger;

        public EfficiencyReportApiController(
            IEfficiencyReportService service,
            IModelService modelService,
            IEfficiencyExcelExporter excel,
            IEfficiencyPdfExporter pdf,
            ILogger<EfficiencyReportApiController> logger)
        {
            _service = service;
            _modelService = modelService;
            _excel = excel;
            _pdf = pdf;
            _logger = logger;
        }

        // ------------------------------------------------------------------ JSON for the screen
        [HttpGet]
        [HasAnyPermission("Operations:View", "Efficiency:View")]
        public async Task<IActionResult> Get(
            [FromQuery] string from, [FromQuery] string to,
            [FromQuery] string? granularity, [FromQuery] string? werks,
            [FromQuery] string? floorId, [FromQuery] string? lineId)
        {
            //var (query, error) = await BuildQueryAsync(from, to, granularity, werks, floorId, lineId, includeDaily: false);
            // PDF needs the daily data when its exporter uses the Daily collection.
            var (query, error) = await BuildQueryAsync(
                from, to, granularity, werks, floorId, lineId,
                includeDaily: true);

            if (error != null) return error;

            try
            {
                return Ok(await _service.GetReportAsync(query!));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error building efficiency report");
                return StatusCode(500, "Error building efficiency report");
            }
        }

        // ------------------------------------------------------------------ line dropdown
        [HttpGet("lines")]
        [HasAnyPermission("Operations:View", "Efficiency:View")]
        public async Task<IActionResult> GetLines([FromQuery] string? werks, [FromQuery] string? floorId)
        {
            try
            {
                var lines = await _service.GetLinesAsync(werks, floorId);

                var allowed = await GetRestrictedLineIdsAsync();
                if (allowed != null)
                    lines = lines.Where(l => allowed.Contains(l.LineId, StringComparer.OrdinalIgnoreCase)).ToList();

                return Ok(lines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading lines for efficiency report");
                return StatusCode(500, "Error loading lines");
            }
        }

        // ------------------------------------------------------------------ Excel
        [HttpGet("export/excel")]
        [HasAnyPermission("Operations:View", "Efficiency:View")]
        public async Task<IActionResult> ExportExcel(
            [FromQuery] string from, [FromQuery] string to,
            [FromQuery] string? granularity, [FromQuery] string? werks,
            [FromQuery] string? floorId, [FromQuery] string? lineId)
        {
            var (query, error) = await BuildQueryAsync(from, to, granularity, werks, floorId, lineId, includeDaily: true);
            if (error != null) return error;

            try
            {
                var report = await _service.GetReportAsync(query!);
                var bytes = _excel.Build(report);
                return File(bytes, XlsxContentType, FileName(report, "xlsx"));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting efficiency report to Excel");
                return StatusCode(500, "Error exporting efficiency report");
            }
        }

        // ------------------------------------------------------------------ PDF (FastReport)
        [HttpGet("export/pdf")]
        [HasAnyPermission("Operations:View", "Efficiency:View")]
        public async Task<IActionResult> ExportPdf(
            [FromQuery] string from, [FromQuery] string to,
            [FromQuery] string? granularity, [FromQuery] string? werks,
            [FromQuery] string? floorId, [FromQuery] string? lineId)
        {
            var (query, error) = await BuildQueryAsync(from, to, granularity, werks, floorId, lineId, includeDaily: false);
            if (error != null) return error;

            try
            {
                var report = await _service.GetReportAsync(query!);
                var bytes = _pdf.Build(report);
                return File(bytes, "application/pdf", FileName(report, "pdf"));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting efficiency report to PDF");
                return StatusCode(500, "Error exporting efficiency report");
            }
        }

        // ================================================================== helpers

        /// <summary>
        /// Validates the request and applies the same per-employee line restriction as
        /// /api/models/efficiency: a restricted user can never see lines outside their list,
        /// whatever the client sends.
        /// </summary>
        private async Task<(EfficiencyReportQuery? Query, IActionResult? Error)> BuildQueryAsync(
            string from, string to, string? granularity, string? werks,
            string? floorId, string? lineId, bool includeDaily)
        {
            if (!TryParseDate(from, out var fromDate) || !TryParseDate(to, out var toDate))
                return (null, BadRequest(new { message = "Invalid date. Use yyyyMMdd for from and to." }));

            if (!Enum.TryParse<ReportGranularity>(granularity, ignoreCase: true, out var g))
                g = ReportGranularity.Weekly;

            var requestedLines = string.IsNullOrWhiteSpace(lineId)
                ? null
                : lineId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

            var restricted = await GetRestrictedLineIdsAsync();
            if (restricted != null)
            {
                if (restricted.Count == 0)
                    return (null, NotFound());

                // Intersect with what the client asked for; nothing asked = everything they may see.
                requestedLines = requestedLines == null
                    ? restricted
                    : requestedLines.Where(x => restricted.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList();

                if (requestedLines.Count == 0)
                    return (null, Forbid());

                werks = null;
                floorId = null;
            }

            return (new EfficiencyReportQuery
            {
                From = fromDate,
                To = toDate,
                Granularity = g,
                Werks = werks,
                FloorId = floorId,
                LineIds = requestedLines,
                IncludeDaily = includeDaily
            }, null);
        }

        /// <summary>null = user is unrestricted; otherwise the LINE_IDs they may see (possibly empty).</summary>
        private async Task<List<string>?> GetRestrictedLineIdsAsync()
        {
            var empId = User.FindFirst("EmpId")?.Value;
            if (!EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
                return null;

            var names = lineNumbers.Select(n => $"Line {n}").ToList();
            var ids = await _modelService.GetLineIdsByNamesAsync(names);
            return (ids ?? new List<string>()).Select(x => x.Trim()).ToList();
        }

        private static bool TryParseDate(string? s, out DateTime d) =>
            DateTime.TryParseExact(s, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);

        private static string FileName(EfficiencyReportDto r, string ext) =>
            $"EfficiencyReport_{r.Granularity}_{r.From}_to_{r.To}_{DateTime.Now:yyyyMMdd-HHmmss}.{ext}";
    }
}
