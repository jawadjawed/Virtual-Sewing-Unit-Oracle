using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        private readonly ILogger<MachineBrandsApiController> _logger;

        public MachineBrandsApiController(IMachineBrandService service, ILogger<MachineBrandsApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetPaged([FromQuery] MachineBrandFilterDto filter) =>
            Ok(await _service.GetPagedAsync(filter));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            return result is null ? NotFound() : Ok(result);
        }

        [HttpGet("lookup")]
        public async Task<IActionResult> GetLookup() => Ok(await _service.GetLookupAsync());

        [HttpPost]
        [HasPermission("Operations", "Insert")]
        public Task<IActionResult> Create([FromBody] CreateMachineBrandDto dto) =>
            ExecuteAsync(async () =>
            {
                var requestId = Request.Headers["X-Request-ID"].FirstOrDefault();
                var result = await _service.CreateAsync(dto, requestId);
                return CreatedAtAction(nameof(GetById), new { id = result.BrandId }, result);
            });

        [HttpPut("{id:int}")]
        [HasPermission("Operations", "Update")]
        public Task<IActionResult> Update(int id, [FromBody] UpdateMachineBrandDto dto) =>
            ExecuteAsync(async () => Ok(await _service.UpdateAsync(dto with { BrandId = id })));

        [HttpDelete("{id:int}")]
        [HasPermission("Operations", "Delete")]
        public Task<IActionResult> Delete(int id) =>
            ExecuteAsync(async () =>
            {
                await _service.DeleteAsync(id);
                return NoContent();
            });

        // One place for error-to-status mapping
        private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
        {
            try
            {
                return await action();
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
                _logger.LogError(ex, "Machine brand operation failed");
                return StatusCode(500, new { message = "Something went wrong. Please try again." });
            }
        }
    }
}