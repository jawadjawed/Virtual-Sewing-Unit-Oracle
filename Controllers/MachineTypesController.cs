using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Route("machine-types")]  // Base route
    [Authorize(Roles = "Admin, Operations")]

    public class MachineTypesController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        { return View(); }
    }
}
