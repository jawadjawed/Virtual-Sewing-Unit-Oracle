//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;

//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;
//using Virtual_Sweing_Unit_Web_Based.Services;
//using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers
//{
//    [Authorize(Roles = "Admin, Operations,Efficiency")]
//    public class InductionReportController : Controller
//    {
//        private readonly IInductionReportService _service;
//        private readonly ILogger<InductionReportController> _logger;

//        public InductionReportController(IInductionReportService service, ILogger<InductionReportController> logger)
//        {
//            _service = service;
//            _logger = logger;
//        }

//        public IActionResult Index() => View();

//        [HttpGet]
//        public async Task<IActionResult> Filters(
//            DateTime from, DateTime to,
//            string? line, string? customer, string? style, string? po, string? workOrder)
//        {
//            try
//            {
//                if (from == default || to == default)
//                    return BadRequest("Please select From and To dates.");
//                if (to.Date < from.Date)
//                    return BadRequest("To date cannot be earlier than From date.");

//                var options = await _service.GetFilterOptionsAsync(new InductionReportFilter
//                {
//                    FromDate = from.ToString("yyyyMMdd"),
//                    ToDate = to.ToString("yyyyMMdd"),
//                    Line = line,
//                    Customer = customer,
//                    Style = style,
//                    PoNo = po,
//                    WorkOrder = workOrder
//                });

//                return Json(options);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error loading induction report filters");
//                return StatusCode(500, "Could not load filter options.");
//            }
//        }

//        [HttpGet]
//        public async Task<IActionResult> Data(
//            DateTime from, DateTime to,
//            string? line, string? customer, string? style, string? po, string? workOrder,
//            bool groupByLine = true)
//        {
//            try
//            {
//                if (from == default || to == default)
//                    return BadRequest("Please select From and To dates.");
//                if (to.Date < from.Date)
//                    return BadRequest("To date cannot be earlier than From date.");

//                var result = await _service.GetReportAsync(new InductionReportFilter
//                {
//                    FromDate = from.ToString("yyyyMMdd"),
//                    ToDate = to.ToString("yyyyMMdd"),
//                    Line = line,
//                    Customer = customer,
//                    Style = style,
//                    PoNo = po,
//                    WorkOrder = workOrder,
//                    GroupByLine = groupByLine
//                });

//                return Json(result);   // default camelCase; dictionary keys (sizes) are kept as-is
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error loading induction report");
//                return StatusCode(500, "Could not load the report.");
//            }
//        }
//    }
//}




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
            List<string>? line, List<string>? customer, List<string>? style, List<string>? po, List<string>? workOrder, List<string>? fabricColor)
        {
            try
            {
                if (from == default || to == default)
                    return BadRequest("Please select From and To dates.");
                if (to.Date < from.Date)
                    return BadRequest("To date cannot be earlier than From date.");

                var options = await _service.GetFilterOptionsAsync(new InductionReportFilter
                {
                    FromDate = from.ToString("yyyyMMdd"),
                    ToDate = to.ToString("yyyyMMdd"),
                    Line = line ?? new List<string>(),
                    Customer = customer ?? new List<string>(),
                    Style = style ?? new List<string>(),
                    PoNo = po ?? new List<string>(),
                    WorkOrder = workOrder ?? new List<string>(),
                    FabricColor = fabricColor ?? new List<string>()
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
            List<string>? line, List<string>? customer, List<string>? style, List<string>? po, List<string>? workOrder, List<string>? fabricColor,
            bool groupByLine = true)
        {
            try
            {
                if (from == default || to == default)
                    return BadRequest("Please select From and To dates.");
                if (to.Date < from.Date)
                    return BadRequest("To date cannot be earlier than From date.");

                var result = await _service.GetReportAsync(new InductionReportFilter
                {
                    FromDate = from.ToString("yyyyMMdd"),
                    ToDate = to.ToString("yyyyMMdd"),
                    Line = line ?? new List<string>(),
                    Customer = customer ?? new List<string>(),
                    Style = style ?? new List<string>(),
                    PoNo = po ?? new List<string>(),
                    WorkOrder = workOrder ?? new List<string>(),
                    FabricColor = fabricColor ?? new List<string>(),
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