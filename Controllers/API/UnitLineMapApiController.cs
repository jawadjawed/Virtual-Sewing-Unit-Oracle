using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.UnitLineMap;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [ApiController]
    [Route("api/unit-line-map")]
    public class UnitLineMapApiController : ControllerBase
    {
        private readonly IUnitLineMapService _service;
        private readonly ILogger<UnitLineMapApiController> _logger;

        public UnitLineMapApiController(IUnitLineMapService service, ILogger<UnitLineMapApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet("units")]
        public Task<IActionResult> Units() => Run(() => _service.GetUnitsAsync());

        [HttpGet("lines")]
        public Task<IActionResult> Lines() => Run(() => _service.GetLinesAsync());

        [HttpGet("employees")]
        public Task<IActionResult> Employees([FromQuery] string? term) =>
            Run(() => _service.SearchEmployeesAsync(term));

        [HttpPost("units")]
        public Task<IActionResult> Save([FromBody] UnitLineMapSaveRequest request) =>
            Run(() => _service.SaveUnitAsync(request));

        // POST instead of DELETE: avoids IIS/WebDAV blocking the DELETE verb
        [HttpPost("units/{unitId}/delete")]
        public Task<IActionResult> Delete(string unitId) =>
            Run(() => _service.DeleteUnitAsync(unitId));

        private async Task<IActionResult> Run<T>(Func<Task<UnitLineMapResult<T>>> action)
        {
            try
            {
                var result = await action();
                return result.Success ? Ok(result) : BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UnitLineMap API failed");
                return StatusCode(500, UnitLineMapResult<T>.Fail(ex.Message));
            }
        }
    }
}
