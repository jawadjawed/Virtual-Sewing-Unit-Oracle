using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.MachineMaster;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [ApiController]
    [Route("api/machinemaster")]
    [Authorize(Roles ="Admin,Operations")]
    public class MachineMasterApiController : ControllerBase
    {
        private readonly IMachineMasterService _service;
        private readonly ILogger<MachineMasterApiController> _logger;

        public MachineMasterApiController(IMachineMasterService service, ILogger<MachineMasterApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<MachineMasterDto>>> GetAll()
        {
            try
            {
                var machines = await _service.GetAllMachinesAsync();
                return Ok(machines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API error fetching machines");
                return StatusCode(500, new { message = "Error fetching machine data" });
            }
        }

        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<MachineMasterDto>>> Search([FromQuery] string term)
        {
            try
            {
                var machines = await _service.SearchMachinesAsync(term);
                return Ok(machines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API error searching machines");
                return StatusCode(500, new { message = "Search failed" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<MachineMasterDto>> GetById(int id)
        {
            try
            {
                var machine = await _service.GetMachineByIdAsync(id);
                if (machine == null)
                    return NotFound();
                return Ok(machine);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API error fetching machine {Id}", id);
                return StatusCode(500, new { message = "Error fetching machine" });
            }
        }
    }
}