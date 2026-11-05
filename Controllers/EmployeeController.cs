// Controllers/EmployeeController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Virtual_Sweing_Unit_Web_Based.Models.Options;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin,Scanner")]
    public class EmployeeController : Controller
    {
        private readonly IEmployeeService _employeeService;
        private readonly ILogger<EmployeeController> _logger;
        private readonly IOptionsMonitor<ScanHistoryOptions> _scanHistoryOptions;

        public EmployeeController(
            IEmployeeService employeeService,
            ILogger<EmployeeController> logger,
            IOptionsMonitor<ScanHistoryOptions> scanHistoryOptions)
        {
            _employeeService = employeeService;
            _logger = logger;
            _scanHistoryOptions = scanHistoryOptions;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Scan()
        {
            return View();
        }

        public IActionResult ActiveSessions()
        {
            return View();
        }

        // Legacy history: scans BEFORE ScanHistory:NewModuleStartDate (operations from ZPP_VS_OPERATION)
        public IActionResult History(string empId)
        {
            ViewBag.EmpId = empId;
            ViewBag.HistoryCutoff = _scanHistoryOptions.CurrentValue.NewModuleStartDate;
            return View();
        }

        // Current history: scans ON/AFTER ScanHistory:NewModuleStartDate (operations from ZPP_VS_OP_MASTER)
        public IActionResult HistoryCurrent(string empId)
        {
            ViewBag.EmpId = empId;
            ViewBag.HistoryCutoff = _scanHistoryOptions.CurrentValue.NewModuleStartDate;
            return View();
        }
    }
}