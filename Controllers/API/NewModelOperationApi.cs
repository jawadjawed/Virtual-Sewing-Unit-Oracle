//using DocumentFormat.OpenXml.Spreadsheet;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
//using Virtual_Sweing_Unit_Web_Based.Services;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
//{
//    [ApiController]
//    [Route("api/newmodel-operations")]
//    [Authorize(Roles = "Admin, Operations")]
//    public class NewModelOperationsApiController : ControllerBase
//    {
//        private readonly INewModelOperationService _service;
//        private readonly ILogger<NewModelOperationsApiController> _logger;

//        public NewModelOperationsApiController(INewModelOperationService service, ILogger<NewModelOperationsApiController> logger)
//        {
//            _service = service;
//            _logger = logger;
//        }

//        private string? CurrentUser =>
//            User.FindFirst("EmpId")?.Value ?? User.Identity?.Name;

//        /// <summary>GET /api/model-operations?modelId=5</summary>
//        [HttpGet]
//        public async Task<IActionResult> GetByModel([FromQuery] string modelId)
//        {
//            if (string.IsNullOrWhiteSpace(modelId))
//                return BadRequest(new { message = "modelId query parameter is required" });

//            try { return Ok(await _service.GetByModelAsync(modelId)); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to list operations for model {ModelId}", modelId);
//                return StatusCode(500, new { message = "Failed to load model operations" });
//            }
//        }

//        [HttpPost]
//        public async Task<IActionResult> Create([FromBody] NewCreateModelOperationDto dto)
//        {
//            try
//            {
//                var created = await _service.CreateAsync(dto, CurrentUser);
//                return Ok(created);
//            }
//            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
//            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to map operation {OpMId} to model {MdlMstrId}", dto.OpMId, dto.MdlMstrId);
//                return StatusCode(500, new { message = "Failed to add operation to model" });
//            }
//        }

//        [HttpPut("{id}")]
//        public async Task<IActionResult> Update(string id, [FromBody] NewUpdateModelOperationDto dto)
//        {
//            try { return Ok(await _service.UpdateAsync(id, dto, CurrentUser)); }
//            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to update model operation {Id}", id);
//                return StatusCode(500, new { message = "Failed to update model operation" });
//            }
//        }

//        [HttpDelete("{id}")]
//        public async Task<IActionResult> Delete(string id)
//        {
//            try
//            {
//                await _service.DeleteAsync(id);
//                return Ok(new { message = "Operation removed from model" });
//            }
//            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
//            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to delete model operation {Id}", id);
//                return StatusCode(500, new { message = "Failed to remove operation" });
//            }
//        }
//    }
//}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{
    [ApiController]
    [Route("api/newmodel-operations")]
    [Authorize(Roles = "Admin, Operations")]
    public class NewModelOperationsApiController : ControllerBase
    {
        private readonly INewModelOperationService _service;
        private readonly ILogger<NewModelOperationsApiController> _logger;

        public NewModelOperationsApiController(INewModelOperationService service, ILogger<NewModelOperationsApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        private string? CurrentUser =>
            User.FindFirst("EmpId")?.Value ?? User.Identity?.Name;

        /// <summary>GET /api/newmodel-operations?modelId=5</summary>
        [HttpGet]
        public async Task<IActionResult> GetByModel([FromQuery] string? modelId)
        {
            if (string.IsNullOrWhiteSpace(modelId))
                return BadRequest(new { message = "modelId query parameter is required" });

            try { return Ok(await _service.GetByModelAsync(modelId)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list operations for model {ModelId}", modelId);
                return StatusCode(500, new { message = "Failed to load model operations" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] NewCreateModelOperationDto dto)
        {
            try
            {
                var created = await _service.CreateAsync(dto, CurrentUser);
                return Ok(created);
            }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to map operation {OpMId} to model {MdlMstrId}", dto.OpMId, dto.MdlMstrId);
                return StatusCode(500, new { message = "Failed to add operation to model" });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] NewUpdateModelOperationDto dto)
        {
            try { return Ok(await _service.UpdateAsync(id, dto, CurrentUser)); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update model operation {Id}", id);
                return StatusCode(500, new { message = "Failed to update model operation" });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _service.DeleteAsync(id);
                return Ok(new { message = "Operation removed from model" });
            }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete model operation {Id}", id);
                return StatusCode(500, new { message = "Failed to remove operation" });
            }
        }
    }
}