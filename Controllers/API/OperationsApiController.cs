

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Models;

using Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation;
using Virtual_Sweing_Unit_Web_Based.Services;
using static Virtual_Sweing_Unit_Web_Based.Models.DTO.LineHistoryDto;
using static Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation.AvailableMachineDto;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.Api
{

    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin,Operations")]
    public class OperationsApiController : ControllerBase
    {
        private readonly IOperationService _operationService;
        private readonly IMachineService _machineService;
        private readonly ILogger<OperationsApiController> _logger;

        public OperationsApiController(
            IOperationService operationService,
            IMachineService machineService,
            ILogger<OperationsApiController> logger)
        {
            _operationService = operationService;
            _machineService = machineService;
            _logger = logger;
        }

        [HttpGet("debug/test-history")]
        [AllowAnonymous]
        public async Task<IActionResult> TestHistoryQuery()
        {
            try
            {
                _logger.LogInformation("🧪 Running direct history query test...");

                var filter = new MachineAssignmentHistoryFilterDto
                {
                    Page = 1,
                    PageSize = 5,
                    IsCurrent = null
                };

                _logger.LogInformation("Filter: {@Filter}", filter);

                var result = await _operationService.GetHistoryPagedAsync(filter);

                return Ok(new
                {
                    success = true,
                    totalCount = result.TotalCount,
                    itemCount = result.Items.Count(),
                    sampleItems = result.Items.Take(3).Select(i => new {
                        i.AssignmentId,
                        i.OperationId,
                        i.OperationName,
                        i.MachineTagno,
                        i.LineName,
                        i.AssignedDt,
                        i.IsCurrent
                    }),
                    message = "Query succeeded!"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Direct query test FAILED");

                return StatusCode(500, new
                {
                    success = false,
                    error = ex.Message,
                    inner = ex.InnerException?.Message,
                    stack = ex.StackTrace,
                    hint = "Check: 1) Table ZPP_VS_MACHASG_H exists, 2) Column names match, 3) DECIMAL timestamp handling"
                });
            }
        }
        // POST: api/operations/{id}/assign-machine
        [HttpPost("{id}/assign-machine")]
        [HasPermission("Operations", "Insert")]
        public async Task<ActionResult<MachineAssignmentResponseDto>> AssignMachine(int id,
            [FromBody] MachineAssignmentRequestDto dto)
        {
            try
            {
                dto.OperationId = id;
                var result = await _operationService.AssignMachineAsync(dto);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning machine to operation {OperationId}", id);
                return StatusCode(500, new { error = "Failed to assign machine" });
            }
        }
        [HttpPost("{id}/release-machine")]
        [HasPermission("Operations", "Update")]
        public async Task<ActionResult<MachineAssignmentResponseDto>> ReleaseMachine(int id,
       [FromBody] MachineReleaseRequestDto dto)
        {
            try
            {
                var request = new MachineAssignmentRequestDto
                {
                    OperationId = id,
                    MachineId = null,
                    Notes = dto.Notes,
                    PerformedBy = dto.PerformedBy
                };

                var result = await _operationService.ReleaseMachineAsync(request);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error releasing machine from operation {OperationId}", id);
                return StatusCode(500, new { error = "Failed to release machine" });
            }
        }
        // GET: api/operations/{id}/machine-history
        [HttpGet("{id}/machine-history")]
        public async Task<ActionResult<IEnumerable<MachineAssignmentHistoryDto>>> GetMachineHistory(int id)
        {
            try
            {
                var history = await _operationService.GetAssignmentHistoryAsync(id);
                return Ok(history);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving machine history for operation {OperationId}", id);
                return StatusCode(500, new { error = "Failed to retrieve history" });
            }
        }
        // GET: api/operations/machine-assignments/current
        [HttpGet("machine-assignments/current")]
        public async Task<ActionResult<IEnumerable<MachineAssignmentHistoryDto>>> GetCurrentAssignments(
            [FromQuery] int? machineId)
        {
            try
            {
                var assignments = await _operationService.GetCurrentAssignmentsAsync(machineId);
                return Ok(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving current machine assignments");
                return StatusCode(500, new { error = "Failed to retrieve assignments" });
            }
        }
        [HttpGet("machines/lookup")]
        public async Task<ActionResult<IEnumerable<MachineLookupDto>>> GetMachineLookup([FromQuery] int? excludeOperationId = null)
        {
            try
            {
                _logger.LogInformation("GetMachineLookup called, excludeOperationId: {ExcludeOperationId}", excludeOperationId);

                var machines = await _operationService.GetMachineLookupAsync(excludeOperationId);

                _logger.LogInformation("Retrieved {Count} available machines", machines?.Count() ?? 0);
                return Ok(machines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving machine lookup");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // GET: api/operations/machines/all
        // NEW: full machine list for FILTER dropdowns. Unlike machines/lookup above,
        // this does not exclude machines currently assigned to an operation — a
        // history filter needs to be able to find busy machines too.
        [HttpGet("machines/all")]
        public async Task<ActionResult<IEnumerable<MachineLookupDto>>> GetAllMachines()
        {
            try
            {
                var machines = await _operationService.GetAllMachinesLookupAsync();
                return Ok(machines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving full machine list");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<ActionResult<Models.DTO.Operation.PagedResult<OperationDto>>> GetPaged(
            [FromQuery] OperationFilterDto filter)
        {
            try
            {
                var result = await _operationService.GetPagedAsync(filter);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving operations list");
                return StatusCode(500, new { error = "Failed to retrieve operations" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<OperationDto>> GetById(int id)
        {
            try
            {
                var operation = await _operationService.GetByIdAsync(id);

                if (operation == null)
                {
                    return NotFound(new { error = $"Operation {id} not found" });
                }

                return Ok(operation);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving operation {OperationId}", id);
                return StatusCode(500, new { error = "Failed to retrieve operation" });
            }
        }



        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public async Task<ActionResult<OperationDto>> Create([FromBody] CreateOperationDto dto)
        {
            try
            {
                _logger.LogInformation("Received create request: {@Dto}", dto);

                if (!ModelState.IsValid)
                {
                    var errors = string.Join(", ", ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage));
                    _logger.LogWarning("Model validation failed: {Errors}", errors);
                    return BadRequest(new { error = "Validation failed", details = errors });
                }

                if (string.IsNullOrWhiteSpace(dto.OperationName))
                {
                    return BadRequest(new { error = "Operation name is required" });
                }

                _logger.LogInformation("Calling service CreateAsync...");
                var created = await _operationService.CreateAsync(dto);
                _logger.LogInformation("Service returned successfully with ID: {Id}", created?.OperationId);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = created.OperationId },
                    created);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation creation attempt");
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception in Create action: {Message}", ex.Message);
                _logger.LogError(ex, "Stack trace: {StackTrace}", ex.StackTrace);
                if (ex.InnerException != null)
                {
                    _logger.LogError(ex.InnerException, "Inner exception: {Message}", ex.InnerException.Message);
                }

                return StatusCode(500, new
                {
                    error = "Failed to create operation",
                    detail = ex.Message,
                    inner = ex.InnerException?.Message
                });
            }
        }
        [HttpPut("{id}")]
        [HasPermission("Operations", "Update")]
        public async Task<ActionResult<OperationDto>> Update(
            int id,
            [FromBody] newUpdateOperationDto dto)
        {
            try
            {
                if (id != dto.OperationId)
                {
                    return BadRequest(new { error = "ID mismatch" });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var updated = await _operationService.UpdateAsync(dto);
                return Ok(updated);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating operation {OperationId}", id);
                return StatusCode(500, new { error = "Failed to update operation" });
            }
        }

        [HttpGet("machines/test")]
        public async Task<ActionResult<object>> TestMachineLookup()
        {
            try
            {
                var machines = await _machineService.GetLookupAsync();
                return Ok(new
                {
                    count = machines?.Count() ?? 0,
                    machines = machines,
                    type = machines?.GetType().Name
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message, stack = ex.StackTrace });
            }
        }

        [HttpGet("models/lookup")]
        public async Task<ActionResult<IEnumerable<ModelLookupDto>>> GetModelLookup()
        {
            try
            {
                var models = await _operationService.GetModelLookupAsync();
                return Ok(models);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving model lookup");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("lines/lookup")]
        public async Task<ActionResult<IEnumerable<LineLookupDto>>> GetLineLookup()
        {
            try
            {
                var lines = await _operationService.GetLineLookupAsync();
                return Ok(lines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving line lookup");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // GET: api/operations/machine-history
        [HttpGet("machine-history")]
        public async Task<ActionResult<Models.DTO.Operation.PagedResult<MachineAssignmentHistoryDto>>> GetMachineHistory(
            [FromQuery] int? machineId = null,
            [FromQuery] int? operationId = null,
            [FromQuery] int? lineId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null,
            [FromQuery] bool? isCurrent = null,
            [FromQuery] string? searchTerm = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var filter = new MachineAssignmentHistoryFilterDto
                {
                    MachineId = machineId,
                    OperationId = operationId,
                    LineId = lineId,
                    FromDate = fromDate,
                    ToDate = toDate,
                    IsCurrent = isCurrent,
                    SearchTerm = searchTerm,
                    Page = page,
                    PageSize = pageSize
                };

                var result = await _operationService.GetHistoryPagedAsync(filter);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving machine history");
                return StatusCode(500, new { error = "Failed to retrieve history" });
            }
        }

        // GET: api/operations/lines/history?lineId=5&fromDate=2026-01-01&toDate=2026-08-19
        // NEW: line-wise, date-wise view — for each production line, grouped by day,
        // which machine ran which operation.
        [HttpGet("lines/history")]
        public async Task<ActionResult<IEnumerable<LineHistoryGroupDto>>> GetLineWiseHistory(
            [FromQuery] int? lineId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            try
            {
                var result = await _operationService.GetLineWiseHistoryAsync(lineId, fromDate, toDate);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving line-wise history");
                return StatusCode(500, new { error = "Failed to retrieve line-wise history" });
            }
        }

        [HttpDelete("{id}")]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _operationService.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting operation {OperationId}", id);
                return StatusCode(500, new { error = "Failed to delete operation" });
            }
        }
    }
    public class MachineReleaseRequestDto
    {
        public string? Notes { get; set; }
        public string? PerformedBy { get; set; }
    }
}



