// Controllers/Api/BundleApiController.cs
using CMT_Offline_Testing.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMT_Offline_Testing.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin,Inline")]
    public class BundleApiController : ControllerBase
    {
        private readonly ICmtOfflineService _offlineService;

        public BundleApiController(ICmtOfflineService offlineService)
        {
            _offlineService = offlineService;
        }

        [HttpGet("info/{bndId}")]
        public async Task<IActionResult> GetBundleInfo(string bndId)
        {
            var info = await _offlineService.GetBundleInfoAsync(bndId);
            return Ok(info);
        }

        [HttpGet("validate/{bndId}")]
        public async Task<IActionResult> ValidateBundle(string bndId)
        {
            var isValid = await _offlineService.ValidateBundleForOffline(bndId);
            return Ok(new { isValid });
        }
    }
}