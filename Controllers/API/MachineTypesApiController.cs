using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [ApiController]
    [Route("api/machine-types")]
    [Authorize(Roles = "Admin,Operations")]
    public class MachineTypesController : ControllerBase
    {
        private readonly IMachineTypeService _service;
        private readonly ILogger<MachineTypesController> _logger;

        public MachineTypesController(IMachineTypeService service, ILogger<MachineTypesController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<MachineTypeDto>>> GetAll(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 100,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? sortColumn = null,
            [FromQuery] bool sortDesc = false)
        {
            var filter = new MachineTypeFilterDto(
                SearchTerm: searchTerm,
                SortColumn: sortColumn,
                SortDesc: sortDesc,
                Page: page,
                PageSize: pageSize);

            return Ok(await _service.GetPagedAsync(filter));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<MachineTypeDto>> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            return result is null ? NotFound() : Ok(result);
        }

        [HttpGet("lookup")]
        public async Task<ActionResult<IEnumerable<MachineTypeLookupDto>>> GetLookup() =>
            Ok(await _service.GetLookupAsync());

        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public async Task<ActionResult<MachineTypeDto>> Create([FromBody] CreateMachineTypeDto dto)
        {
            try
            {
                var result = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = result.TypeId }, result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating machine type");
                return StatusCode(500, new { message = "Failed to create machine type." });
            }
        }

        [HttpPut("{id:int}")]
        [HasPermission("Operations", "Update")]
        public async Task<ActionResult<MachineTypeDto>> Update(int id, [FromBody] UpdateMachineTypeDto dto)
        {
            try
            {
                // Route ID wins over body ID
                return Ok(await _service.UpdateAsync(dto with { TypeId = id }));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating machine type {Id}", id);
                return StatusCode(500, new { message = "Failed to update machine type." });
            }
        }

        [HttpDelete("{id:int}")]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _service.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting machine type {Id}", id);
                return StatusCode(500, new { message = "Failed to delete machine type." });
            }
        }
    }
}