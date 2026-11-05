// Controllers/OperationsController.cs
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Microsoft.AspNetCore.Authorization;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles ="Admin, Operations")]
    public class OperationsController : Controller
    {
        private readonly IOperationService _operationService;
        private readonly ILogger<OperationsController> _logger;

        public OperationsController(IOperationService operationService, ILogger<OperationsController> logger)
        {
            _operationService = operationService;
            _logger = logger;
        }

        // GET: /Operations
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Operations/Test/5
        [HttpGet]
        public async Task<IActionResult> Test(int id)
        {
            var operation = await _operationService.GetByIdAsync(id);

            if (operation == null)
            {
                return Content($"No operation found with ID {id}");
            }

            return Json(new
            {
                success = true,
                data = operation,
                message = $"Found operation: {operation.OperationName}"
            });
        }

        // GET: /Operations/Create
        [HttpGet]

        public IActionResult Create()
        {
            _logger.LogInformation("Create action called");

            ViewBag.IsEdit = false;
            ViewBag.OperationId = 0;

            // Return the Create view with empty model
            return View();
        }

        // GET: /Operations/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            _logger.LogInformation("Edit action started for ID: {Id}", id);

            try
            {
                // Fetch the operation from service
                var operation = await _operationService.GetByIdAsync(id);

                _logger.LogInformation("Service returned: {@Operation}", operation);

                if (operation == null)
                {
                    _logger.LogWarning("Operation with ID {Id} not found in database", id);
                    TempData["ErrorMessage"] = $"Operation with ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Set ViewBag for view identification
                ViewBag.IsEdit = true;
                ViewBag.OperationId = id;

                _logger.LogInformation("Passing operation to view: ID={Id}, Name={Name}, SAM={SAM}",
                    operation.OperationId,
                    operation.OperationName,
                    operation.OperationSam);

                // CRITICAL: Return the Create view but pass the operation as Model
                // This allows reusing the same Create.cshtml for both create and edit
                return View("Create", operation);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception in Edit action for ID {Id}", id);
                TempData["ErrorMessage"] = "Error loading operation data: " + ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }
    }
}