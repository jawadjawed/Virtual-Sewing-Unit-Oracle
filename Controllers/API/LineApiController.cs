//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Authorization;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
//using Virtual_Sweing_Unit_Web_Based.Models.Dtos;
//using Virtual_Sweing_Unit_Web_Based.Services;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers.Api
//{
//    [Route("api/line")]
//    [ApiController]
//    [Authorize(Roles = "Admin,Operations")]
//    public class LinesApiController : ControllerBase
//    {
//        private readonly ILineService _service;
//        public LinesApiController(ILineService service) => _service = service;

//        [HttpGet]
//        public async Task<ActionResult<IEnumerable<LineDto>>> GetAll([FromQuery] string? werks, [FromQuery] string? floorId)
//            => Ok(await _service.GetAllLinesAsync(werks, floorId));

//        [HttpGet("{id}")]
//        public async Task<ActionResult<LineDto>> GetById(int id)
//        {
//            var line = await _service.GetLineByIdAsync(id);
//            return line == null ? NotFound() : Ok(line);
//        }

//        [HttpPost]
//        [HasPermission("Operations","Insert")]
//        public async Task<ActionResult<LineDto>> Create([FromBody] CreateLineDto dto)
//        {
//            try
//            {
//                var created = await _service.CreateLineAsync(dto);
//                return CreatedAtAction(nameof(GetById), new { id = created.LineId }, created);
//            }
//            catch (ArgumentException ex) { return BadRequest(ex.Message); }
//        }

//        [HttpPut("{id}")]
//        [HasPermission("Operations", "Update")]
//        public async Task<IActionResult> Update(int id, [FromBody] UpdateLineDto dto)
//        {
//            if (id != dto.LineId) return BadRequest("ID mismatch.");
//            try
//            {
//                await _service.UpdateLineAsync(dto);
//                return NoContent();
//            }
//            catch (ArgumentException ex) { return BadRequest(ex.Message); }
//        }

//        [HttpDelete("{id}")]
//        [HasPermission("Operations", "Delete")]
//        public async Task<IActionResult> Delete(int id)
//        {
//            try
//            {
//                await _service.DeleteLineAsync(id);
//                return NoContent();
//            }
//            catch (ArgumentException ex) { return NotFound(ex.Message); }
//            catch (InvalidOperationException ex) { return Conflict(ex.Message); }
//        }
//        [HttpGet("machines/available")]

//        public async Task<ActionResult<IEnumerable<MachineDto>>> GetAvailableMachines()
//        {
//            var machines = await _service.GetAvailableMachinesAsync();
//            return Ok(machines);
//        }

//        [HttpGet("{lineId}/machines")]
//        public async Task<ActionResult<IEnumerable<MachineDto>>> GetAssignedMachines(int lineId)
//        {
//            var machines = await _service.GetAssignedMachinesAsync(lineId);
//            return Ok(machines);
//        }

//        [HttpPost("{lineId}/machines/{machineId}")]
//        public async Task<IActionResult> AssignMachine(int lineId, int machineId)
//        {
//            try
//            {
//                await _service.AssignMachineAsync(lineId, machineId);
//                return Ok();
//            }
//            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
//            {
//                return BadRequest(ex.Message);
//            }
//        }

//        [HttpDelete("{lineId}/machines/{machineId}")]
//        public async Task<IActionResult> RemoveMachine(int lineId, int machineId)
//        {
//            try
//            {
//                await _service.RemoveMachineAsync(lineId, machineId);
//                return Ok();
//            }
//            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
//            {
//                return BadRequest(ex.Message);
//            }
//        }
//    }
//}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Dtos;
using Virtual_Sweing_Unit_Web_Based.Models.Exceptions;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.Api
{
    [Route("api/line")]
    [ApiController]
    [Authorize(Roles = "Admin,Operations")]
    public class LinesApiController : ControllerBase
    {
        private readonly ILineService _service;
        private readonly ILogger<LinesApiController> _logger;

        public LinesApiController(ILineService service, ILogger<LinesApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        private const string UnexpectedError =
            "An unexpected error occurred. Please try again or contact support.";

        // ====================== LINES ======================

        [HttpGet]
        public async Task<ActionResult<IEnumerable<LineDto>>> GetAll(
            [FromQuery] string? werks, [FromQuery] string? floorId, [FromQuery] string? search)
            => Ok(await _service.GetAllLinesAsync(werks, floorId, search));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<LineDto>> GetById(int id)
        {
            var line = await _service.GetLineByIdAsync(id);
            return line == null ? NotFound() : Ok(line);
        }

        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public async Task<ActionResult<LineDto>> Create([FromBody] CreateLineDto dto)
        {
            try
            {
                var created = await _service.CreateLineAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.LineId }, created);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create line '{LineName}'", dto.LineName);
                return StatusCode(StatusCodes.Status500InternalServerError, UnexpectedError);
            }
        }

        [HttpPut("{id:int}")]
        [HasPermission("Operations", "Update")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateLineDto dto)
        {
            if (id != dto.LineId) return BadRequest("ID mismatch.");
            try
            {
                await _service.UpdateLineAsync(dto);
                return NoContent();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update line {LineId}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, UnexpectedError);
            }
        }

        [HttpDelete("{id:int}")]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _service.DeleteLineAsync(id);
                return NoContent();
            }
            catch (ArgumentException ex) { return NotFound(ex.Message); }
            // MachineInUseException derives from InvalidOperationException, so it lands here too.
            catch (InvalidOperationException ex) { return Conflict(ex.Message); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete line {LineId}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, UnexpectedError);
            }
        }

        // ====================== MACHINES ======================

        [HttpGet("machines/available")]
        public async Task<ActionResult<IEnumerable<MachineDto>>> GetAvailableMachines()
            => Ok(await _service.GetAvailableMachinesAsync());

        [HttpGet("{lineId:int}/machines")]
        public async Task<ActionResult<IEnumerable<MachineDto>>> GetAssignedMachines(int lineId)
            => Ok(await _service.GetAssignedMachinesAsync(lineId));

        [HttpPost("{lineId:int}/machines/{machineId:int}")]
        [HasPermission("Operations", "Insert")]
        public async Task<IActionResult> AssignMachine(int lineId, int machineId)
        {
            try
            {
                await _service.AssignMachineAsync(lineId, machineId);
                return Ok();
            }
            catch (MachineInUseException ex) { return Conflict(ex.Message); }
            catch (ArgumentException ex) { return NotFound(ex.Message); }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to assign machine {MachineId} to line {LineId}", machineId, lineId);
                return StatusCode(StatusCodes.Status500InternalServerError, UnexpectedError);
            }
        }

        [HttpDelete("{lineId:int}/machines/{machineId:int}")]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> RemoveMachine(int lineId, int machineId)
        {
            try
            {
                await _service.RemoveMachineAsync(lineId, machineId);
                return Ok();
            }
            catch (MachineInUseException ex) { return Conflict(ex.Message); }
            catch (ArgumentException ex) { return NotFound(ex.Message); }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove machine {MachineId} from line {LineId}", machineId, lineId);
                return StatusCode(StatusCodes.Status500InternalServerError, UnexpectedError);
            }
        }
    }
}