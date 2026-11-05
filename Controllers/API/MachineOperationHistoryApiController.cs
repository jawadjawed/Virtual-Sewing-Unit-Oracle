using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles ="Admin,Operations")]
    public class MachineOperationHistoryApiController : ControllerBase
    {
        private readonly IOperationService _operationService;
        private readonly ILogger<MachineOperationHistoryApiController> _logger;

        public MachineOperationHistoryApiController(
            IOperationService operationService,
            ILogger<MachineOperationHistoryApiController> logger)
        {
            _operationService = operationService;
            _logger = logger;
        }

        // GET: api/machineoperationhistoryapi?machineId=1&operationId=2&fromDate=2024-01-01&toDate=2024-12-31&isCurrent=true&searchTerm=xyz&page=1&pageSize=10
        [HttpGet]
        public async Task<ActionResult<PagedResult<MachineAssignmentHistoryDto>>> GetHistory(
            [FromQuery] MachineAssignmentHistoryFilterDto filter)
        {
            try
            {
                _logger.LogInformation("Fetching machine assignment history with filters: {@Filter}", filter);

                // Validate pagination
                if (filter.Page < 1) filter.Page = 1;
                if (filter.PageSize < 1) filter.PageSize = 10;
                if (filter.PageSize > 100) filter.PageSize = 100;

                var result = await _operationService.GetHistoryPagedAsync(filter);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving machine assignment history");
                return StatusCode(500, new { error = "Failed to retrieve history data", detail = ex.Message });
            }
        }

        // GET: api/machineoperationhistoryapi/operation/5
        [HttpGet("operation/{operationId}")]
        public async Task<ActionResult<IEnumerable<MachineAssignmentHistoryDto>>> GetByOperation(int operationId)
        {
            try
            {
                var history = await _operationService.GetAssignmentHistoryAsync(operationId);
                return Ok(history);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving history for operation {OperationId}", operationId);
                return StatusCode(500, new { error = "Failed to retrieve operation history" });
            }
        }

        // GET: api/machineoperationhistoryapi/machine/5
        [HttpGet("machine/{machineId}")]
        public async Task<ActionResult<IEnumerable<MachineAssignmentHistoryDto>>> GetByMachine(int machineId)
        {
            try
            {
                var history = await _operationService.GetHistoryByMachineAsync(machineId);
                return Ok(history);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving history for machine {MachineId}", machineId);
                return StatusCode(500, new { error = "Failed to retrieve machine history" });
            }
        }
    }
}