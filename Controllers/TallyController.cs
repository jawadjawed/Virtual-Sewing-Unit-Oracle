using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Models.Tally;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.ViewModels;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin, Inline, QC Checker")]
    public class TallyController : Controller
  
    {
        private readonly TallyService _tallyService;

        public TallyController(TallyService tallyService)
        {
            _tallyService = tallyService;
        }

        //private string GetUserName()
        //{
        //    var raw = User.Identity?.Name ?? "unknown";
        //    var name = raw.Contains('@') ? raw.Split('@')[0] : raw;
        //    return name.Length > 20 ? name[..20] : name;
        //}
        private string GetEmpId()
        {
            var empId = User.FindFirst("EmpId")?.Value?.Trim();
            if (string.IsNullOrEmpty(empId))
                throw new UnauthorizedAccessException("EmpId claim is missing. Please sign in again.");
            return empId;
        }
        // ---------------------------------------------------------------
        //  MAIN PAGE
        // ---------------------------------------------------------------
        [HttpGet]
        //public async Task<IActionResult> Index(int page = 1, int pageSize = 12,
        //    string? lineId = null, string? search = null, string? style = null,string? poNo = null, DateTime? dateFrom = null, DateTime? dateTo = null)
        //{
        //    if (page < 1) page = 1;
        //    if (pageSize is < 1 or > 100) pageSize = 12;

        //    var lines = await _tallyService.GetLinesAsync();
        //    var (cards, totalCount, pageNumber, size) =
        //        await _tallyService.GetScannedCardsPagedAsync(page, pageSize, lineId, search,style,poNo, dateFrom, dateTo);

        //    var vm = new CutPaperIndexViewModel
        //    {
        //        Lines = lines.Select(l => new LineOption { LineId = l.LineId, LineName = l.LineName }).ToList(),
        //        Cards = cards,
        //        PageNumber = pageNumber,
        //        PageSize = size,
        //        TotalCount = totalCount,
        //        TotalPages = (int)Math.Ceiling(totalCount / (double)size),
        //        FilterLineId = lineId,
        //        FilterSearch = search,
        //        FilterStyle = style,
        //        FilterPoNo = poNo,
        //        FilterDateFrom = dateFrom,
        //        FilterDateTo = dateTo
        //    };

        //    return View(vm);
        //}
        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = 12,
    string? lineId = null, string? search = null,
    string? style = null, string? poNo = null,
    DateTime? dateFrom = null, DateTime? dateTo = null)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 100) pageSize = 12;

            var lines = await _tallyService.GetLinesAsync();
            var (cards, totalCount, pageNumber, size) =
                await _tallyService.GetScannedCardsPagedAsync(page, pageSize, lineId, search, style, poNo, dateFrom, dateTo);

            var vm = new CutPaperIndexViewModel
            {
                Lines = lines.Select(l => new LineOption { LineId = l.LineId, LineName = l.LineName }).ToList(),
                Cards = cards,
                PageNumber = pageNumber,
                PageSize = size,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(totalCount / (double)size),
                FilterLineId = lineId,
                FilterSearch = search,
                FilterStyle = style,
                FilterPoNo = poNo,
                FilterDateFrom = dateFrom,
                FilterDateTo = dateTo
            };
            return View(vm);
        }
        [HttpGet]
        public async Task<IActionResult> GetLines()
        {
            var lines = await _tallyService.GetLinesAsync();
            return Json(lines.Select(l => new { l.LineId, l.LineName }).ToList());
        }

        // ---------------------------------------------------------------
        //  SIZE AVAILABILITY (read-only, drives the size modal)
        // ---------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> SizeAvailability(string rngId)
        {
            if (string.IsNullOrWhiteSpace(rngId))
                return BadRequest(new { error = "Range ID is required." });

            var sizes = await _tallyService.GetSizeAvailabilityAsync(rngId.Trim());
            if (sizes.Count == 0)
                return BadRequest(new { error = $"❌ '{rngId}' is not a valid cut-paper range. Please scan a valid cut paper." });

            return Json(new
            {
                rngId,
                sizes = sizes.Select(s => new
                {
                    s.Size,
                    s.TotalBundles,
                    s.TotalPieces,
                    s.ScannedBundles,
                    s.AssignedLineId,
                    s.AssignedLineName,
                    s.Status
                })
            });
        }

        // ---------------------------------------------------------------
        //  ASSIGN / EDIT SIZES (POST — writes data)
        // ---------------------------------------------------------------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignCutPaper(AssignRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.RngId) || string.IsNullOrWhiteSpace(req.LineId))
                return BadRequest(new { error = "Range ID and Line ID are required." });

            var rngId = req.RngId.Trim();
            var (ok, msg) = await _tallyService.AssignAsync(rngId, req.LineId, req.Sizes, req.WholePaper, GetEmpId());
            if (!ok) return StatusCode(409, new { error = msg });

            var dto = await _tallyService.GetLineCardAsync(rngId, req.LineId);
            if (dto == null) return StatusCode(500, new { error = "Saved, but the card could not be loaded. Refresh the page." });
            return PartialView("_CutPaperCard", dto);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCutPaperSizes(AssignRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.RngId) || string.IsNullOrWhiteSpace(req.LineId))
                return BadRequest(new { error = "Range ID and Line ID are required." });

            var rngId = req.RngId.Trim();
            var (ok, msg) = await _tallyService.UpdateSizesAsync(rngId, req.LineId, req.Sizes, GetEmpId());
            if (!ok) return StatusCode(409, new { error = msg });

            var dto = await _tallyService.GetLineCardAsync(rngId, req.LineId);
            if (dto == null) return StatusCode(500, new { error = "Saved, but the card could not be loaded. Refresh the page." });
            return PartialView("_CutPaperCard", dto);
        }

        // ---------------------------------------------------------------
        //  CHANGE LINE / DELETE
        // ---------------------------------------------------------------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCutPaperLine(string rngId, string currentLineId, string newLineId)
        {
            if (string.IsNullOrWhiteSpace(rngId) || string.IsNullOrWhiteSpace(currentLineId) || string.IsNullOrWhiteSpace(newLineId))
                return BadRequest(new { error = "Range ID, current line and new line are all required." });

            var (success, message) = await _tallyService.UpdateCutPaperLineAsync(rngId, currentLineId, newLineId, GetEmpId());
            if (!success)
                return StatusCode(409, new { error = message });

            // If the target line already held other sizes of this range, the card shows the merged set.
            var dto = await _tallyService.GetLineCardAsync(rngId, newLineId);
            if (dto == null) return StatusCode(500, new { error = "Updated, but the card could not be loaded. Refresh the page." });
            return PartialView("_CutPaperCard", dto);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCutPaper(string rngId, string lineId)
        {
            if (string.IsNullOrWhiteSpace(rngId) || string.IsNullOrWhiteSpace(lineId))
                return BadRequest(new { error = "Range ID and Line ID are required." });

            var (success, message) = await _tallyService.DeleteCutPaperAsync(rngId, lineId);
            if (!success)
                return StatusCode(409, new { error = message });

            return Ok(new { message });
        }


        [HttpGet("/Tally/Detail/{rngId}")]
        public async Task<IActionResult> Detail(string rngId, string? lineId = null)
        {
            if (string.IsNullOrWhiteSpace(rngId)) return NotFound();
            var dto = await _tallyService.GetCutPaperTallyAsync(rngId, lineId);
            return dto == null ? NotFound() : View(dto);
        }
    }
}