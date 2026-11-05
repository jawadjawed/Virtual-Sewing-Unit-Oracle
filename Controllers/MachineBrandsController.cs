
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Route("machine-brands")]  // Base route
    [Authorize(Roles = "Admin, Operations")]
    public class MachineBrandsController : Controller
    {
        [HttpGet]  // ← This makes it respond to GET /machine-brands
        public IActionResult Index()
        {
            ViewData["Title"] = "Machine Brands";
            return View();
        }
    }
}