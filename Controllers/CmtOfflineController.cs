// Controllers/CmtOfflineController.cs
using CMT_Offline_Testing.Models.DTOs;
using CMT_Offline_Testing.Models.ViewModels;
using CMT_Offline_Testing.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Virtual_Sweing_Unit_Web_Based.Authorization;

namespace CMT_Offline_Testing.Controllers
{
    [Authorize(Roles ="Admin,Inline")]
    public class CmtOfflineController : Controller
    {
        private readonly ICmtOfflineService _offlineService;

        public CmtOfflineController(ICmtOfflineService offlineService)
        {
            _offlineService = offlineService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var viewModel = new CmtOfflineViewModel
            {
                OfflineDate = DateTime.Now,
                OfflineTime = DateTime.Now.TimeOfDay,
                AutoTagPrevious = true
            };
            return View(viewModel);
        }

        //[HttpPost]
        //[HasPermission("Inline", "Update")]
        //public async Task<IActionResult> PerformOffline([FromBody] OfflineRequestDto request)
        //{
        //    var userName = User.Identity?.Name ?? "SYSTEM";
        //    var result = await _offlineService.PerformOfflineAsync(request, userName);

        //    if (result.Success)
        //    {
        //        return Json(new { success = true, message = result.Message });
        //    }

        //    return Json(new { success = false, message = result.Message });
        //}

        [HttpPost]
        [HasPermission("Inline", "Update")]
        public async Task<IActionResult> PerformOffline([FromBody] OfflineRequestDto request)
        {
            // Use Employee ID, not display name
            var empId = User.FindFirst("EmpId")?.Value        
                        ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? "SYSTEM";

            var result = await _offlineService.PerformOfflineAsync(request, empId);

            return Json(new { success = result.Success, message = result.Message });
        }
    }
}