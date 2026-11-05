using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.MachineMaster;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    public class MachineMasterController : Controller
    {
        private readonly IMachineMasterService _service;
        private readonly ILogger<MachineMasterController> _logger;

        public MachineMasterController(IMachineMasterService service, ILogger<MachineMasterController> logger)
        {
            _service = service;
            _logger = logger;
        }

        // GET: /MachineMaster
        public async Task<IActionResult> Index()
        {
            try
            {
                var machines = await _service.GetAllMachinesAsync();
                // DEBUG: Check what's coming back
                if (!machines.Any())
                {
                    _logger.LogWarning("No machines returned from service!");
                    // Return view with error message
                    ViewBag.Error = "No data found in database. Check if VIRTUALSEWING_MACHINE table has records.";
                }

                return View(machines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading machine master list");
                TempData["ErrorMessage"] = "Failed to load machine data";
                return View(new List<MachineMasterDto>());
            }
        }

        // GET: /MachineMaster/Search?searchTerm=xxx
        [HttpGet]
        public async Task<IActionResult> Search(string searchTerm)
        {
            try
            {
                var machines = await _service.SearchMachinesAsync(searchTerm);
                return PartialView("_MachineGridPartial", machines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching machines");
                return BadRequest("Search failed");
            }
        }
    }
}