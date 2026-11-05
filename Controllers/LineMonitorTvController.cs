// Controllers/LineMonitorTvController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Route("LineMonitorTv")]
    [Authorize(Roles = "Admin, Operations")]
    public class LineMonitorTvController : Controller
    {
        private readonly ILineMonitorRepository _repository;

        public LineMonitorTvController(ILineMonitorRepository repository)
        {
            _repository = repository;
        }

        // ✅ GET: /LineMonitorTv  or  /LineMonitorTv/Index
        [Route("")]
        [Route("Index")]
        public async Task<IActionResult> Index()
        {
            return View();
        }

        // ✅ GET: /LineMonitorTv/api/production-status
        [Route("api/production-status")]
        [HttpGet]
        public async Task<IActionResult> GetProductionStatus()
        {
            var data = await _repository.GetProductionStatusAsync();
            return Ok(data);
        }
    }
}