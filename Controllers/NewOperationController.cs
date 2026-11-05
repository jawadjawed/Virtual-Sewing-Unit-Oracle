using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{

    [Authorize(Roles = "Admin, Operations")]
    public class NewOperationController : Controller
    {
        private readonly IModelService _modelService;
        private readonly ILogger<NewOperationController> _logger;

        public NewOperationController(IModelService modelService, ILogger<NewOperationController> logger)
        {
            _modelService = modelService;
            _logger = logger;
        }

        public IActionResult Index() => View();

        public async Task<IActionResult> ModelOperations()
        {
            try
            {
                // Master models for the picker dropdown
                ViewBag.Models = await _modelService.GetAllMastersAsync();
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading model operations page");
                return View("Error");
            }
        }

        public IActionResult MachineAssignments() => View();
    }
}
