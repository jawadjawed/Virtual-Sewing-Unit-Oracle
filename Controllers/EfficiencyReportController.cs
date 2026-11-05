using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
   
    [Authorize(Roles = "Admin, Operations,Efficiency")]
    public class EfficiencyReportController : Controller
    {
        private readonly IModelService _modelService;
        private readonly ILogger<EfficiencyReportController> _logger;

        public EfficiencyReportController(IModelService modelService, ILogger<EfficiencyReportController> logger)
        {
            _modelService = modelService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var empId = User.FindFirst("EmpId")?.Value;

                string? restrictedLineName = null;
                if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
                {
                    var ids = await _modelService.GetLineIdsByNamesAsync(
                        lineNumbers.Select(n => $"Line {n}").ToList());

                    if (ids != null && ids.Any())
                        restrictedLineName = $"Line {lineNumbers.Min()} - Line {lineNumbers.Max()}";
                }

                // The API enforces the restriction; this is only for the banner on the page.
                ViewBag.RestrictedLineName = restrictedLineName;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading efficiency report page");
                return View("Error");
            }
        }
    }
}
