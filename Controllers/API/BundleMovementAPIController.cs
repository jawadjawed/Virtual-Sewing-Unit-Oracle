using FastReport;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.BundleMovement;

using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers.API
{

    [ApiController]
    [Route("api/bundle-movement")]
    public class BundleMovementController : ControllerBase
    {
        private readonly IBundleMovementService _service;
        private readonly ILogger<BundleMovementController> _logger;

        public BundleMovementController(IBundleMovementService service, ILogger<BundleMovementController> logger)
        {
            _service = service;
            _logger = logger;
        }


        [HttpGet("processes")]
        public async Task<IActionResult> GetProcesses(CancellationToken ct)
        {
            var data = await _service.GetProcessesAsync(ct);
            return Ok(ApiResponse<IEnumerable<ProcessDTO>>.Ok(data));
        }


        [HttpGet("process/{processId}")]
        public async Task<IActionResult> GetMovements(string processId, CancellationToken ct)
        {
            try
            {
                await _service.GetProcessOrThrowAsync(processId, ct);
                var data = await _service.GetMovementsAsync(processId, ct);
                return Ok(ApiResponse<IEnumerable<BundleMovementDTO>>.Ok(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ApiResponse<object>.Fail(ex.Message));
            }
        }


        [HttpGet("bundle/{bndid}")]
        public async Task<IActionResult> GetBundleDetails(string bndid, CancellationToken ct)
        {
            try
            {
                var bundle = await _service.GetBundleDetailsAsync(bndid, ct);
                if (bundle is null)
                    return NotFound(ApiResponse<object>.Fail($"Bundle '{bndid}' not found."));

                return Ok(Models.ApiResponse<BundleDetailsDTO>.Ok(bundle));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<object>.Fail(ex.Message));
            }
        }


        [HttpPost("scan-in")]
        public async Task<IActionResult> ScanIn([FromBody] ScanInRequestDTO request, CancellationToken ct)
        {
            try
            {
                var result = await _service.ScanInAsync(request, ct);
                return Ok(Models.DTO.BundleMovement.ApiResponse<ScanInResultDTO>.Ok(result, "Bundle scanned in successfully."));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<object>.Fail(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiResponse<object>.Fail(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scan-in failed for {@Request}", request);
                return StatusCode(500, ApiResponse<object>.Fail("Unexpected error during scan-in."));
            }
        }


        [HttpGet("scan-out/check")]
        public async Task<IActionResult> ScanOutCheck([FromQuery] string bndid, [FromQuery] string processId, CancellationToken ct)
        {
            try
            {
                var prompt = await _service.ScanOutCheckAsync(
                    new ScanOutCheckRequestDto { Bndid = bndid, ProcessId = processId }, ct);
                return Ok(ApiResponse<ScanOutPromptDto>.Ok(prompt));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<object>.Fail(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ApiResponse<object>.Fail(ex.Message));
            }
        }

        /// <summary>Step 2 of scan-out: commits actual pieces + remarks. Triggered by Save (or Enter).</summary>
        [HttpPost("scan-out")]
        public async Task<IActionResult> ScanOut([FromBody] ScanOutRequestDto request, CancellationToken ct)
        {
            try
            {
                await _service.ScanOutAsync(request, ct);
                return Ok(ApiResponse<object>.Ok(new { }, "Bundle scanned out successfully."));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<object>.Fail(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(Models.DTO.BundleMovement.ApiResponse<object>.Fail(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scan-out failed for {@Request}", request);
                return StatusCode(500, ApiResponse<object>.Fail("Unexpected error during scan-out."));
            }
        }
    }
}
