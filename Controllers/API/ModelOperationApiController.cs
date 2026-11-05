using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation;
using Virtual_Sweing_Unit_Web_Based.Services;

[ApiController]
[Route("api/model-operations")]
[Authorize(Roles = "Admin,Operations")]
public class ModelOperationApiController : ControllerBase
{
    private readonly IModelOperationService _service;
    private readonly ILogger<ModelOperationApiController> _logger;
    private readonly IModelService _modelService;  // For master model operations

    public ModelOperationApiController(
        IModelOperationService service,
        IModelService modelService,
        ILogger<ModelOperationApiController> logger)
    {
        _service = service;
        _modelService = modelService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ModelOperationMappingDto>>> GetAll([FromQuery] ModelOperationFilterCriteriaDto filter)
    {
        try
        {
            var mappings = await _service.GetAllMappingsAsync(filter);
            return Ok(mappings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving mappings");
            return StatusCode(500, new { message = "Error retrieving mappings", error = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ModelOperationMappingDto>> GetById(int id)
    {
        try
        {
            var mapping = await _service.GetMappingByIdAsync(id);
            return Ok(mapping);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving mapping {Id}", id);
            return StatusCode(500, new { message = "Error retrieving mapping", error = ex.Message });
        }
    }

    [HttpGet("by-model-master/{modelMasterId:int}")]
    public async Task<ActionResult<ProductionModelWithOperationsDto>> GetByModelMaster(int modelMasterId)
    {
        try
        {
            var result = await _service.GetModelWithOperationsAsync(modelMasterId);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving operations for model master {ModelMasterId}", modelMasterId);
            return StatusCode(500, new { message = "Error retrieving model operations", error = ex.Message });
        }
    }

    [HttpGet("available-operations/{modelMasterId:int}")]
    public async Task<ActionResult<IEnumerable<AvailableOperationForMappingDto>>> GetAvailableOperations(int modelMasterId)
    {
        try
        {
            var operations = await _service.GetAvailableOperationsAsync(modelMasterId);
            return Ok(operations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving available operations");
            return StatusCode(500, new { message = "Error retrieving available operations", error = ex.Message });
        }
    }

    [HttpPost]
    [HasPermission("Operations", "Insert")]
    public async Task<ActionResult<ModelOperationMappingDto>> Create([FromBody] CreateModelOperationMappingDto dto)
    {
        try
        {
            var created = await _service.CreateMappingAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.MapId }, created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating mapping");
            return StatusCode(500, new { message = "Error creating mapping", error = ex.Message });
        }
    }

    [HttpPost("bulk")]
    [HasPermission("Operations", "Insert")]
    public async Task<ActionResult> CreateBulk([FromBody] BulkCreateModelOperationMappingDto dto)
    {
        try
        {
            var result = await _service.CreateBulkMappingsAsync(dto);
            if (result)
                return Ok(new { message = "Operations mapped successfully" });
            else
                return Ok(new { message = "No new operations to map" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bulk mappings");
            return StatusCode(500, new { message = "Error creating mappings", error = ex.Message });
        }
    }

    [HttpPut("{id}/sequence")]
    [HasPermission("Operations", "Update")]
    public async Task<IActionResult> UpdateSequence(int id, [FromBody] UpdateSequenceOrderDto dto)
    {
        if (id != dto.MapId)
            return BadRequest(new { message = "ID mismatch" });

        try
        {
            await _service.UpdateSequenceAsync(id, dto.SequenceOrder);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating sequence");
            return StatusCode(500, new { message = "Error updating sequence", error = ex.Message });
        }
    }

    // NEW: Toggle by model+operation
    [HttpPost("toggle")]
    [HasPermission("Operations", "Update")]
    public async Task<IActionResult> ToggleStatus(int modelMasterId, int operationId, bool activate)
    {
        try
        {
            await _service.ToggleMappingStatusByOperationAsync(modelMasterId, operationId, activate);
            return Ok(new { message = "Status changed" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling status");
            return StatusCode(500, new { message = "Error toggling status", error = ex.Message });
        }
    }

    // NEW: Remove by model+operation
    [HttpDelete("remove")]
    [HasPermission("Operations", "Delete")]
    public async Task<IActionResult> Remove(int modelMasterId, int operationId)
    {
        try
        {
            await _service.DeleteByModelAndOperationAsync(modelMasterId, operationId);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing mapping");
            return StatusCode(500, new { message = "Error removing mapping", error = ex.Message });
        }
    }

    // MODIFIED: Reorder using operation IDs
    [HttpPost("reorder/{modelMasterId}")]
    [HasPermission("Operations", "Update")]
    public async Task<IActionResult> Reorder(int modelMasterId, [FromBody] List<int> orderedOperationIds)
    {
        try
        {
            await _service.ReorderOperationsByOperationIdsAsync(modelMasterId, orderedOperationIds);
            return Ok(new { message = "Reordered successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reordering operations");
            return StatusCode(500, new { message = "Error reordering", error = ex.Message });
        }
    }

    // Old mapId-based delete – kept for backward compatibility, but no longer used by new UI
    [HttpDelete("{id}")]
    [HasPermission("Operations", "Delete")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _service.DeleteMappingAsync(id);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting mapping");
            return StatusCode(500, new { message = "Error deleting mapping", error = ex.Message });
        }
    }
}