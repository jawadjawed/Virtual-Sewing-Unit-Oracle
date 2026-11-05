using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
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
            // Create filter DTO using positional constructor - ALL parameters required
            var filter = new MachineTypeFilterDto(
                SearchTerm: searchTerm,
                SortColumn: sortColumn,
                SortDesc: sortDesc,
                Page: page,
                PageSize: pageSize
            );

            var result = await _service.GetPagedAsync(filter);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<MachineTypeDto>> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpGet("lookup")]
        public async Task<ActionResult<IEnumerable<MachineLookupDto>>> GetLookup()
        {
            var result = await _service.GetLookupAsync();
            return Ok(result);
        }

        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public async Task<ActionResult<MachineTypeDto>> Create([FromBody] CreateMachineTypeDto dto)
        {
            try
            {
                _logger.LogInformation("Creating new machine type: {TypeName}", dto.TypeName);
                var result = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = result.TypeId }, result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating machine type");
                return StatusCode(500, new { message = ex.Message });
            }
        }

        //[HttpPut("{id:int}")]
        //public async Task<ActionResult<MachineTypeDto>> Update(int id, [FromBody] UpdateMachineTypeDto dto)
        //{
        //    try
        //    {
        //        // CRITICAL FIX: Create new DTO with route ID using positional constructor
        //        // Don't modify the incoming DTO (init-only properties)
        //        var correctedDto = new UpdateMachineTypeDto(
        //            TypeId: id,  // Use route ID, ignore dto.TypeId
        //            TypeName: dto.TypeName
        //        );

        //        _logger.LogInformation("Updating machine type ID {Id} to name {Name}", id, correctedDto.TypeName);

        //        var result = await _service.UpdateAsync(correctedDto);
        //        return Ok(result);
        //    }
        //    catch (KeyNotFoundException ex)
        //    {
        //        _logger.LogWarning("Machine type {Id} not found for update", id);
        //        return NotFound(new { message = ex.Message });
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error updating machine type {Id}", id);
        //        return StatusCode(500, new { message = ex.Message });
        //    }
        //}
        [HttpPut("{id:int}")]
        [HasPermission("Operations", "Update")]
        public async Task<ActionResult<MachineTypeDto>> Update(int id, [FromBody] UpdateMachineTypeDto dto)
        {
            try
            {
                // CRITICAL: Create new DTO with route ID (positional record - immutable)
                var updateDto = new UpdateMachineTypeDto(
                    TypeId: id,           // Use route ID
                    TypeName: dto.TypeName // Use name from body
                );

                _logger.LogInformation("Updating machine type ID {Id}", id);

                var result = await _service.UpdateAsync(updateDto);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating machine type");
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                _logger.LogInformation("Deleting machine type ID {Id}", id);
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
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}