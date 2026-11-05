using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Route("BundleMovement")]
    public class BundleMovementViewController : Controller
    {
        private readonly IBundleMovementService _service;
        public BundleMovementViewController(IBundleMovementService service)
        {
            _service = service;
        }



        [HttpGet("{processId}")]
        public async Task<IActionResult> Index(string processId, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(processId))
                return BadRequest("processId is required.");

            try
            {

                var process = await _service.GetProcessOrThrowAsync(processId, ct);

                ViewBag.ProcessId = process.ProcessId;
                ViewBag.PageTitle = process.ProcessName;

                return View("~/Views/BundleMovement/Index.cshtml");
            }
            catch (KeyNotFoundException)
            {

                return NotFound($"Process '{processId}' was not found.");
            }
        }
    }
}
