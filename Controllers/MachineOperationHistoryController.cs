//// Controllers/MachineOperationHistoryController.cs
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Services;

//namespace Virtual_Sweing_Unit_Web_Based.Controllers
//{
//    [Authorize(Roles ="Admin, Operations")]
//    public class MachineOperationHistoryController : Controller
//    {
//        private readonly IMachineOperationHistoryService _historyService;
//        private readonly ILogger<MachineOperationHistoryController> _logger;

//        public MachineOperationHistoryController(
//            IMachineOperationHistoryService historyService,
//            ILogger<MachineOperationHistoryController> logger)
//        {
//            _historyService = historyService;
//            _logger = logger;
//        }
//        // TEST METHOD - Add this
//        [HttpGet("MachineOperationHistory/test")]
//        public IActionResult Test()
//        {
//            _logger.LogInformation("Test method hit at {Time}", DateTime.Now);

//            return Content(@$"
//                ✅ Controller is working!
//                ⏰ Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}
//                🎯 Controller: {GetType().Name}
//                🔧 Action: {nameof(Test)}
//                🌐 Request Path: {Request.Path}
//                🖥️ Host: {Request.Host}
//            ", "text/plain");
//        }

//        // GET: /MachineOperationHistory
//        [HttpGet("MachineOperationHistory/Index")]
//        public IActionResult Index()
//        {
//            _logger.LogInformation("Loading Machine Operation History Index");
//            return View();
//        }

//        // GET: /MachineOperationHistory
        

//        // GET: /MachineOperationHistory/MachineSummary/5
//        public async Task<IActionResult> MachineSummary(int? id)
//        {
//            try
//            {
//                var summaries = await _historyService.GetMachineSummariesAsync(id);
//                return View(summaries);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error loading machine summary");
//                TempData["Error"] = "Failed to load machine summary";
//                return RedirectToAction(nameof(Index));
//            }
//        }
//    }
//}