using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin, Operations,Efficiency")]
    public class InductionReportController : Controller
    {
        private const int MaxRangeDays = 31;   // protects SAP HANA from huge scans

        private readonly IInductionReportService _service;
        private readonly ILogger<InductionReportController> _logger;

        public InductionReportController(IInductionReportService service, ILogger<InductionReportController> logger)
        {
            _service = service;
            _logger = logger;
        }

        public IActionResult Index() => View();

        [HttpGet]
        public async Task<IActionResult> Filters(
    DateTime from, DateTime to,
    string? line, string? customer, string? style, string? po, string? workOrder)
        {
            try
            {
                if (to.Date < from.Date)
                    return BadRequest("To date cannot be earlier than From date.");
                if ((to.Date - from.Date).TotalDays > MaxRangeDays)
                    return BadRequest($"Please select a range of {MaxRangeDays} days or less.");
                var options = await _service.GetFilterOptionsAsync(new InductionReportFilter
                {
                    FromDate = from.ToString("yyyyMMdd"),
                    ToDate = to.ToString("yyyyMMdd"),
                    Line = line,
                    Customer = customer,
                    Style = style,
                    PoNo = po,
                    WorkOrder = workOrder
                });

                return Json(options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading induction report filters");
                return StatusCode(500, "Could not load filter options.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Data(
    DateTime from, DateTime to,
    string? line, string? customer, string? style, string? po, string? workOrder,
    bool groupByLine = true)
        {
            try
            {
                if (to.Date < from.Date)
                    return BadRequest("To date cannot be earlier than From date.");
                if ((to.Date - from.Date).TotalDays > MaxRangeDays)
                    return BadRequest($"Please select a range of {MaxRangeDays} days or less.");

                var result = await _service.GetReportAsync(new InductionReportFilter
                {
                    FromDate = from.ToString("yyyyMMdd"),
                    ToDate = to.ToString("yyyyMMdd"),
                    Line = line,
                    Customer = customer,
                    Style = style,
                    PoNo = po,
                    WorkOrder = workOrder,
                    GroupByLine = groupByLine
                });

                return Json(result);   // default camelCase; dictionary keys (sizes) are kept as-is
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading induction report");
                return StatusCode(500, "Could not load the report.");
            }
        }
    }
}