using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.Dtos;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{

    [Authorize(Roles = "Admin, Operations")]
    public class LineController : Controller
    {
        private readonly ILineService _service;
        public LineController(ILineService service) => _service = service;

        // Index – card listing
        //public async Task<IActionResult> Index()
        //{

        //    var lines = await _service.GetAllLinesAsync(null, null);
        //    Console.WriteLine(JsonSerializer.Serialize(lines));
        //    return View(lines);
        //}
        //public async Task<IActionResult> Index(string? search, string? werks, string? floorId)
        //{
        //    var lines = await _service.GetAllLinesAsync(werks, floorId, search);

        //    return View(lines);
        //}
        public async Task<IActionResult> Index(string? search, string? werks,string? floorId)
        {
            var lines = await _service.GetAllLinesAsync(werks, floorId, search);

            var filterOptions = await _service.GetFilterOptionsAsync();

            ViewBag.Plants = filterOptions.Plants;
            ViewBag.Floors = filterOptions.Floors;

            return View(lines);
        }
        // Create
        [HttpGet]
        
        public IActionResult Create() => View(new CreateLineDto());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Operations", "Insert")]
        public async Task<IActionResult> Create(CreateLineDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            try
            {
                await _service.CreateLineAsync(dto);
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("LineName", ex.Message);
                return View(dto);
            }
        }

        // Edit
        [HttpGet]
        [HasPermission("Operations", "Update")]
        public async Task<IActionResult> Edit(int id)
        {
            var line = await _service.GetLineByIdAsync(id);
            if (line == null) return NotFound();

            return View(new UpdateLineDto
            {
                LineId = line.LineId,
                LineName = line.LineName,
                Werks = line.Werks,
                FloorId = line.FloorId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Operations", "Update")]
        public async Task<IActionResult> Edit(UpdateLineDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            try
            {
                await _service.UpdateLineAsync(dto);
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("LineName", ex.Message);
                return View(dto);
            }
        }

        // Delete
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var line = await _service.GetLineByIdAsync(id);
            if (line == null) return NotFound();
            return View(line);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _service.DeleteLineAsync(id);
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException) { return NotFound(); }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // Machines (assign/remove)
        [HttpGet("{id}/machines", Name = "LineMachines")]
        public async Task<IActionResult> Machines(int id)
        {
            var line = await _service.GetLineByIdAsync(id);
            if (line == null) return NotFound();

            // ViewBag / model for view – available & assigned fetched later by JS (or rendered server‑side)
            ViewBag.LineId = id;
            ViewBag.LineName = line.LineName;
            return View();
        }

        [HttpPost("assign"), ValidateAntiForgeryToken]
        [HasPermission("Operations", "Insert")]
        public async Task<IActionResult> AssignMachine(int lineId, int machineId)
        {
            try
            {
                await _service.AssignMachineAsync(lineId, machineId);
                return RedirectToAction("Machines", new { id = lineId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Machines", new { id = lineId });
            }
        }

        [HttpPost("remove"), ValidateAntiForgeryToken]
        [HasPermission("Operations", "Delete")]
        public async Task<IActionResult> RemoveMachine(int lineId, int machineId)
        {
            try
            {
                await _service.RemoveMachineAsync(lineId, machineId);
                return RedirectToAction("Machines", new { id = lineId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Machines", new { id = lineId });
            }
        }
    }
}