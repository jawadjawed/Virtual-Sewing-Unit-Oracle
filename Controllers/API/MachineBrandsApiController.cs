

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [Route("api/machine-brands")]
    [ApiController]
    [Authorize(Roles = "Admin,Operations")]
    public class MachineBrandsApiController : ControllerBase
    {
        private readonly IMachineBrandService _service;

        public MachineBrandsApiController(IMachineBrandService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetPaged([FromQuery] MachineBrandFilterDto filter)
        {
            var result = await _service.GetPagedAsync(filter);
            Console.WriteLine($"Returning {result.Items.Count} items");
            return Ok(result);
        }

        

 

        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public async Task<IActionResult> Create([FromBody] CreateMachineBrandDto dto)
        {
            try
            {
                // Get request ID from header or body
                var requestId = Request.Headers["X-Request-ID"].FirstOrDefault();

                var result = await _service.CreateAsync(dto, requestId);
                return CreatedAtAction(nameof(GetById), new { id = result.BrandId }, result);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPut("{id:int}")]
        [HasPermission("Operations", "Update")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateMachineBrandDto dto)
        {
            if (id != dto.BrandId) return BadRequest("ID mismatch");
            var result = await _service.UpdateAsync(dto);
            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }

        [HttpGet("lookup")]
        public async Task<IActionResult> GetLookup()
        {
            var result = await _service.GetLookupAsync();
            return Ok(result);
        }
    }
}
