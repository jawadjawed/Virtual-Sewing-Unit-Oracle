// Controllers/ModelOperationController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles ="Admin, Operations")]
    public class ModelOperationController : Controller
    {
        private readonly IModelService _modelService;
        private readonly ILogger<ModelOperationController> _logger;
        private readonly IModelOperationService _modelOperationService;
        private readonly INewModelAssignmentRepository _modelAssignmentRepository; 


        public ModelOperationController(
            IModelService modelService,
            IModelOperationService modelOperationService,
            INewModelAssignmentRepository modelAssignmentRepository, 
            ILogger<ModelOperationController> logger)
        {
            _modelService = modelService;
            _modelOperationService = modelOperationService;
            _modelAssignmentRepository = modelAssignmentRepository; 
            _logger = logger;
        }
        // GET: /ModelOperation/Index
        //public async Task<IActionResult> Index()
        //{
        //    try
        //    {
        //        // Get all master models (reusable definitions)
        //        var masters = await _modelService.GetAllMastersAsync();
        //        var activeMasters = masters.Where(m => m.IsActive).ToList();

        //        // Pass to ViewBag - view expects ModelMasterDto list now
        //        ViewBag.Models = activeMasters;

        //        return View();
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error loading model-operation mapping page");
        //        ViewBag.Models = new List<ModelMasterDto>();
        //        return View();
        //    }
        //}

        public async Task<IActionResult> Index()
        {
            try
            {
                var masters = await _modelService.GetAllMastersAsync();
                var activeMasters = masters.Where(m => m.IsActive).ToList();

                var modelIds = activeMasters.Select(m => m.ModelMasterId).ToList();

                _logger.LogWarning("DEBUG: Fetching lines for modelIds=[{Ids}]", string.Join(",", modelIds));

                var lineLookup = await _modelAssignmentRepository.GetActiveLineNamesByModelMasterIdsAsync(modelIds);

                _logger.LogWarning("DEBUG: lineLookup has {Count} groups", lineLookup.Count);

                foreach (var model in activeMasters)
                {
                    model.AssignedLineNames = lineLookup[model.ModelMasterId].ToList();
                    _logger.LogWarning("DEBUG: Model {Id} ({Code}) -> {Count} lines: [{Lines}]",
                        model.ModelMasterId, model.ModelCode, model.AssignedLineNames.Count,
                        string.Join(",", model.AssignedLineNames));
                }

                ViewBag.Models = activeMasters;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading model-operation mapping page. Full details: {Details}", ex.ToString());
                ViewBag.Models = new List<ModelMasterDto>();
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAvailableOperations(int modelMasterId)
        {
            try
            {
                _logger.LogInformation("Fetching available operations for model master {ModelMasterId}", modelMasterId);

                var operations = await _modelOperationService.GetAvailableOperationsAsync(modelMasterId);

                return Json(operations);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching available operations for model master {ModelMasterId}", modelMasterId);
                return StatusCode(500, new { error = "Failed to load operations", message = ex.Message });
            }
        }

        // GET: /ModelOperation/Configure/5
        public async Task<IActionResult> Configure(int modelMasterId)
        {
            try
            {
                var model = await _modelService.GetMasterByIdAsync(modelMasterId);

                if (model == null)
                {
                    _logger.LogWarning("Model master {ModelMasterId} not found", modelMasterId);
                    return NotFound();
                }

                // Pass individual properties to ViewBag
                ViewBag.ModelMasterId = model.ModelMasterId;
                ViewBag.ModelCode = model.ModelCode;
                ViewBag.ModelName = model.ModelName;
                ViewBag.ModelDescription = model.ModelDescription ?? "Unknown Model";
                ViewBag.Category = model.Category ?? "Uncategorized";

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading configuration for model master {ModelMasterId}", modelMasterId);
                ViewBag.ModelMasterId = modelMasterId;
                ViewBag.ModelCode = "ERROR";
                ViewBag.ModelName = "Error Loading Model";
                ViewBag.ModelDescription = "Error Loading Model";
                ViewBag.Category = "Unknown";
                return View();
            }
        }
    }
}