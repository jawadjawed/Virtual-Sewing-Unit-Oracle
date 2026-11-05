


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin, Operations,Efficiency")]
    public class ModelController : Controller
    {
        private readonly ILineService _lineService;
        private readonly IModelService _modelService;
        private readonly ILogger<ModelController> _logger;

        public ModelController(ILineService lineService, IModelService modelService, ILogger<ModelController> logger)
        {
            _lineService = lineService;
            _modelService = modelService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var lines = await _lineService.GetAllLinesAsync();
                ViewBag.Lines = lines;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading model management page");
                return View("Error");
            }
        }

        //public async Task<IActionResult> Efficiency()
        //{
        //    try
        //    {
        //        var empId = User.FindFirst("EmpId")?.Value;

        //        string? restrictedLineId = null;
        //        string? restrictedLineName = null;

        //        if (EmployeeLineAccessHelper.TryGetRestrictedLineNumber(empId, out var lineNumber))
        //        {
        //            restrictedLineName = $"Line {lineNumber}"; 
        //            restrictedLineId = await _modelService.GetLineIdByNameAsync(restrictedLineName);

        //            if (restrictedLineId == null)
        //                _logger.LogWarning("EmpId {EmpId} maps to {LineName} but no matching LINE_ID was found", empId, restrictedLineName);
        //        }

        //        ViewBag.RestrictedLineId = restrictedLineId;
        //        ViewBag.RestrictedLineName = restrictedLineName;
        //        return View();
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error loading efficiency page");
        //        return View("Error");
        //    }
        //}
        public async Task<IActionResult> Efficiency()
        {
            try
            {
                var empId = User.FindFirst("EmpId")?.Value;

                string? restrictedLineId = null;
                string? restrictedLineName = null;

                if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
                {
                    var restrictedLineNames = lineNumbers.Select(n => $"Line {n}").ToList();
                    var restrictedLineIds = await _modelService.GetLineIdsByNamesAsync(restrictedLineNames);

                    if (restrictedLineIds != null && restrictedLineIds.Any())
                    {
                        restrictedLineId = string.Join(",", restrictedLineIds);
                        restrictedLineName = $"Line {lineNumbers.Min()} - Line {lineNumbers.Max()}";
                    }
                }

                ViewBag.RestrictedLineId = restrictedLineId;
                ViewBag.RestrictedLineName = restrictedLineName;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading efficiency page");
                return View("Error");
            }
        }
        public async Task<IActionResult> LineHistory(int lineId)
        {
            try
            {
                var line = await _lineService.GetLineByIdAsync(lineId);
                if (line == null)
                    return NotFound();

                ViewBag.LineId = lineId;
                ViewBag.LineName = line.LineName;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading line history");
                return View("Error");
            }
        }
    }
}