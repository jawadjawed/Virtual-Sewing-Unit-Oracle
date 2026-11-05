//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation;
//using Virtual_Sweing_Unit_Web_Based.Services;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
//{

//    [ApiController]
//    [Route("api/newoperations")]
//    [Authorize(Roles = "Admin, Operations")]
//    public class NewOperationsApiController : ControllerBase
//    {
//        private readonly InewOperationService _service;
//        private readonly ILogger<NewOperationsApiController> _logger;

//        public NewOperationsApiController(InewOperationService service, ILogger<NewOperationsApiController> logger)
//        {
//            _service = service;
//            _logger = logger;
//        }

//        [HttpGet]
//        public async Task<IActionResult> GetAll()
//        {
//            try { return Ok(await _service.GetAllAsync()); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to list operations");
//                return StatusCode(500, new { message = "Failed to load operations" });
//            }
//        }

//        [HttpGet("{id}")]
//        public async Task<IActionResult> GetById(string id)
//        {
//            var op = await _service.GetByIdAsync(id);
//            return op == null ? NotFound(new { message = $"Operation {id} not found" }) : Ok(op);
//        }

//        [HttpPost]
//        public async Task<IActionResult> Create([FromBody] NewCreateOperationDto dto)
//        {
//            try
//            {
//                var created = await _service.CreateAsync(dto);
//                return CreatedAtAction(nameof(GetById), new { id = created.OpMId }, created);
//            }
//            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to create operation");
//                return StatusCode(500, new { message = "Failed to create operation" });
//            }
//        }
//        [HttpGet("machine-types")]
//        public async Task<IActionResult> GetMachineTypes()
//        {
//            try { return Ok(await _service.GetMachineTypesAsync()); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to load machine types");
//                return StatusCode(500, new { message = "Failed to load machine types" });
//            }
//        }
//        [HttpPut("{id}")]
//        public async Task<IActionResult> Update(string id, [FromBody] NewUpdateOperationDto dto)
//        {
//            try { return Ok(await _service.UpdateAsync(id, dto)); }
//            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
//            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to update operation {Id}", id);
//                return StatusCode(500, new { message = "Failed to update operation" });
//            }
//        }

//        [HttpDelete("{id}")]
//        public async Task<IActionResult> Delete(string id)
//        {
//            try
//            {
//                await _service.DeleteAsync(id);
//                return Ok(new { message = "Operation deleted" });
//            }
//            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
//            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to delete operation {Id}", id);
//                return StatusCode(500, new { message = "Failed to delete operation" });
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
    [Route("api/newoperations")]
    [Authorize(Roles = "Admin, Operations")]
    public class NewOperationsApiController : ControllerBase
    {
        private readonly INewOperationService _service;
        private readonly ILogger<NewOperationsApiController> _logger;

        public NewOperationsApiController(INewOperationService service, ILogger<NewOperationsApiController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try { return Ok(await _service.GetAllAsync()); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list operations");
                return StatusCode(500, new { message = "Failed to load operations" });
            }
        }

        [HttpGet("machine-types")]
        public async Task<IActionResult> GetMachineTypes()
        {
            try { return Ok(await _service.GetMachineTypesAsync()); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load machine types");
                return StatusCode(500, new { message = "Failed to load machine types" });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            try
            {
                var op = await _service.GetByIdAsync(id);
                return op == null ? NotFound(new { message = $"Operation {id} not found" }) : Ok(op);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load operation {Id}", id);
                return StatusCode(500, new { message = "Failed to load operation" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] NewCreateOperationDto dto)
        {
            try
            {
                var created = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.OpMId }, created);
            }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create operation");
                return StatusCode(500, new { message = "Failed to create operation" });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] NewUpdateOperationDto dto)
        {
            try { return Ok(await _service.UpdateAsync(id, dto)); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update operation {Id}", id);
                return StatusCode(500, new { message = "Failed to update operation" });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _service.DeleteAsync(id);
                return Ok(new { message = "Operation deleted" });
            }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete operation {Id}", id);
                return StatusCode(500, new { message = "Failed to delete operation" });
            }
        }
    }
}