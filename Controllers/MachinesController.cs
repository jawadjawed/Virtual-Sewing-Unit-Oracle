using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Route("machines")]  // Base route
    [Authorize(Roles = "Admin, Operations")]
    public class MachinesController : Controller
    {

        [HttpGet]
        public IActionResult Index()
        {
            ViewData["Title"] = "Machine Inventory";
            return View();
        } 
    }
}
