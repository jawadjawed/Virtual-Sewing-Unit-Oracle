

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Buffers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [ApiController]
    [Route("api/newmachine-assignments")]
    [Authorize(Roles = "Admin, Operations")]
    public class NewMachineAssignmentsApiController : ControllerBase
    {
        private readonly INewMachineAssignmentService _service;
        private readonly ILogger<NewMachineAssignmentsApiController> _logger;

        public NewMachineAssignmentsApiController(INewMachineAssignmentService service, ILogger<NewMachineAssignmentsApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>GET /api/newmachine-assignments?asgId=12 — machines assigned under a line assignment.</summary>
        [HttpGet]
        public async Task<IActionResult> GetByAssignment([FromQuery] string? asgId)
        {
            if (string.IsNullOrWhiteSpace(asgId))
                return BadRequest(new { message = "asgId query parameter is required" });

            try { return Ok(await _service.GetAssignmentsAsync(asgId)); }
            //catch (Exception ex)
            //{
            //    _logger.LogError(ex, "Failed to list machine assignments for {AsgId}", asgId);
            //    return StatusCode(500, new { message = "Failed to load machine assignments" });
            //}
            catch (Exception ex)
{
    _logger.LogError(ex, "Error loading machine assignments for AsgId: {AsgId}", asgId);

    return StatusCode(500, new
    {
        message = "Failed to load machine assignments",
        error = ex.Message
    });
}
        }

        [HttpGet("search")]
        public async Task<IActionResult> SearchMachine([FromQuery] string? machineTagNo)
        {
            if (string.IsNullOrWhiteSpace(machineTagNo))
                return BadRequest(new
                {
                    message = "Machine ID is required"
                });

            try
            {
                var result = await _service.SearchMachineAssignmentAsync(machineTagNo);

                if (result == null)
                {
                    return NotFound(new
                    {
                        message = $"No active assignment found for machine {machineTagNo}"
                    });
                }

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("MACHINE SEARCH ERROR: " + ex.ToString());

                return StatusCode(500, new
                {
                    message = "Failed to search machine",
                    error = ex.Message
                });
            }
        }

        /// <summary>GET /api/newmachine-assignments/available?asgId=12&amp;mdlOpId=34 — free machines on the line.</summary>
        [HttpGet("available")]
        public async Task<IActionResult> GetAvailable([FromQuery] string? asgId, [FromQuery] string? mdlOpId)
        {
            if (string.IsNullOrWhiteSpace(asgId))
                return BadRequest(new { message = "asgId query parameter is required" });

            try { return Ok(await _service.GetAvailableMachinesAsync(asgId, mdlOpId)); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list available machines for {AsgId}", asgId);
                return StatusCode(500, new { message = "Failed to load available machines" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Assign([FromBody] NewAssignMachineDto dto)
        {
            try
            {
                var created = await _service.AssignAsync(dto);
                return Ok(created);
            }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
            //catch (Exception ex)
            //{
            //    _logger.LogError(ex, "Failed to assign machine {MachineId} to model-op {MdlOpId}", dto.MachineId, dto.MdlOpId);
            //    return StatusCode(500, new { message = "Failed to assign machine" });
            //}
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to assign machine {MachineId} to model-op {MdlOpId}",
                    dto.MachineId,
                    dto.MdlOpId
                );

                return StatusCode(500, new
                {
                    message = "Failed to assign machine",
                    error = ex.Message
                });
            }
        }

        [HttpDelete("{mlomId}")]
        public async Task<IActionResult> Unassign(string mlomId)
        {
            try
            {
                await _service.UnassignAsync(mlomId);
                return Ok(new { message = "Machine unassigned" });
            }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to unassign {MlomId}", mlomId);
                return StatusCode(500, new { message = "Failed to unassign machine" });
            }
        }
    }
}
