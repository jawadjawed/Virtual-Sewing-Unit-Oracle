using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize(Roles ="Admin, Scanner")]
public class ScanController : Controller
{
    private readonly ILogger<ScanController> _logger;

    public ScanController(ILogger<ScanController> logger)
    {
        _logger = logger;
    }

    [HttpGet]
    [Route("scan/in")]
    public IActionResult ScanIn()
    {
        return View("ScanIn");
    }

    [HttpGet]
    [Route("scan/out")]
    public IActionResult ScanOut()
    {
        return View("ScanOut");
    }
    [HttpGet("scan/history")]
    public IActionResult History() => View("ScanHistory");


    [HttpGet]
    [Route("scan/dashboard")]
    public IActionResult Dashboard()
    {
        return View();
    }
}