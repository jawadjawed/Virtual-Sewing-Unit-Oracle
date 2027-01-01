

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin, QC Checker")]
    [Route("api/qc")]
    [ApiController]
    public class QCController : Controller
    {
        private readonly QCService _service;
        private readonly QCRepository _qcRepo;
        private readonly ILogger<QCController> _logger;
       
        public QCController(QCRepository qcRepo, QCService service, ILogger<QCController> logger )
        {
            _qcRepo = qcRepo;
            _service = service;
            _logger = logger;
          
        }

        //[HttpGet("")]
        //public IActionResult Index() => View();
        [HttpGet("")]
        public IActionResult Index() => View("~/Views/QC/Index.cshtml");

        [HttpGet("/QC/View")]
        public async Task<IActionResult> ViewQc(string bndId)
        {
            var bundle = await _qcRepo.GetBundleDetailsAsync(bndId);
            if (bundle == null) return NotFound("Bundle not found.");

            var inspId = await _qcRepo.GetLatestInspectionIdAsync(bndId);
            if (inspId == null) return NotFound("No inspection found for this bundle.");

            return View(new ViewQcViewModel
            {
                Bundle = bundle,
                InspectionId = inspId,
                Pieces = await _qcRepo.GetPiecesByInspectionAsync(inspId, bundle.LineId)
            });
        }

        [HttpGet("/QC/Edit")]
        [HasPermission("QC Checker", "Update")]
        public async Task<IActionResult> EditQc(string bndId)
        {
            var bundle = await _qcRepo.GetBundleDetailsAsync(bndId);
            if (bundle == null) return NotFound("Bundle not found.");

            var inspId = await _qcRepo.GetLatestInspectionIdAsync(bndId);
            if (inspId == null) return NotFound("No inspection found for this bundle.");

            var actualPcs = await _qcRepo.GetInspectionActualPcsAsync(inspId);
            var pieces = await _qcRepo.GetPiecesByInspectionAsync(inspId, bundle.LineId);

            var editPieces = pieces.Select(p => new PieceEditDto
            {
                InspieceId = p.InspieceId,
                PieceNo = p.PieceNo,
                Status = p.Faults?.FirstOrDefault()?.Status ?? "",
                Faults = p.Faults ?? new List<FaultAssignmentDto>()
            }).ToList();

            return View(new EditQcViewModel
            {
                BndId = bndId,
                InspId = inspId,
                Tpcs = bundle.Tpcs,
                ActualPcs = actualPcs,
                LineId = bundle.LineId,
                Bundle = bundle,
                Pieces = editPieces
            });
        }

        [HttpPost("/QC/Edit")]
        [HasPermission("QC Checker", "Update")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditQc([FromForm] EditQcInputModel model)
        {
            var bundle = await _qcRepo.GetBundleDetailsAsync(model.BndId);
            if (bundle == null) return NotFound("Bundle not found.");

            var inspId = await _qcRepo.GetLatestInspectionIdAsync(model.BndId);
            if (inspId == null || inspId != model.InspId)
                return BadRequest("Inspection does not match this bundle.");

            var validIds = (await _qcRepo.GetPiecesByInspectionAsync(inspId, bundle.LineId))
                .Select(p => p.InspieceId)
                .ToHashSet();

            if (model.Pieces.Any(p => !validIds.Contains(p.InspieceId)))
                return BadRequest("Invalid piece in request.");

            var allowed = new[] { "A", "B", "C", "B-A", "B-C" };
            var changes = model.Pieces.Where(p => !string.IsNullOrEmpty(p.Status)).ToList();

            if (changes.Any(p => !allowed.Contains(p.Status)))
                return BadRequest("Invalid status.");

            foreach (var piece in changes)
                await _qcRepo.UpdatePieceFaultStatusAsync(piece.InspieceId, piece.Status!);

            return RedirectToAction("Detail", "Tally", new { rngId = bundle.RngId, lineId = bundle.LineId });
        }

        [HttpGet("barcode/{bndId}")]
        public async Task<ActionResult<BarcodeDetailsDto>> GetBarcodeDetails(string bndId)
        {
            try
            {
                return Ok(await _service.ScanBarcodeAsync(bndId));
            }
            catch (Exception ex)
            {
                return Failure(ex, "Failed to load bundle.");
            }
        }

        [HttpPost("inspection")]
        [HasPermission("QC Checker", "Insert")]
        public async Task<ActionResult<InspectionDto>> CreateInspection([FromBody] InspectionCreateDto dto)
        {
            var empId = User.FindFirst("EmpId")?.Value?.Trim();
            if (string.IsNullOrEmpty(empId))
                return Unauthorized(new { error = "EmpId is missing. Please sign in again." });

            try
            {
                return Ok(await _service.CreateInspectionAsync(dto.BndId, dto.ActualPcs, empId));
            }
            catch (Exception ex)
            {
                return Failure(ex, "Failed to create inspection. Scan the bundle again.");
            }
        }

        [HttpPost("inspection/add-pieces")]
        [HasPermission("QC Checker", "Insert")]
        public async Task<ActionResult<AddPiecesResultDto>> AddPieces([FromBody] AddPiecesRequest dto)
        {
            var empId = User.FindFirst("EmpId")?.Value?.Trim();
            if (string.IsNullOrEmpty(empId))
                return Unauthorized(new { error = "EmpId is missing. Please sign in again." });

            try
            {
                var result = await _service.AddPiecesAsync(dto.BndId, dto.Count);
                _logger.LogInformation("Added {Count} piece(s). BndId={BndId}, InspId={InspId}, EmpId={EmpId}",
                    dto.Count, dto.BndId, result.InspId, empId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Failure(ex, "Could not add pieces. Scan the bundle again.");
            }
        }

        [HttpGet("inspection/{inspId}/pieces")]
        public async Task<ActionResult<List<PieceDto>>> GetPieces(string inspId, [FromQuery] string lineId) =>
            Ok(await _service.GetPiecesAsync(inspId, lineId));

        [HttpPost("complete")]
        [HasPermission("QC Checker", "Insert")]
        public async Task<IActionResult> Complete([FromBody] CompleteInspectionRequest request)
        {
            try
            {
                var rejected = await _service.CompleteInspectionAsync(request);
                return Ok(new { rejectedPcs = rejected });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to complete inspection. InspId: {InspId}",
                    request.InspId);

                return StatusCode(500, new
                {
                    message = "Failed to save inspection.",
                    error = ex.Message,
                    details = ex.ToString()
                });
            }
        }

        [HttpGet("faults")]
        public async Task<ActionResult<List<FaultDto>>> GetFaults() => Ok(await _service.GetFaultsAsync());

        [HttpGet("operations/{lineId}")]
        public async Task<ActionResult<List<OperationDto>>> GetOperations(string lineId) =>
            Ok(await _service.GetOperationsAsync(lineId));

        [HttpGet("employee")]
        public async Task<ActionResult<EmployeeDto>> GetEmployee(string lineId, string operationId)
        {
            var emp = await _service.GetEmployeeAsync(lineId, operationId);
            return Ok(emp ?? new EmployeeDto { EmployeeId = "N/A", EmployeeName = "Unknown" });
        }
        private BadRequestObjectResult Failure(Exception ex, string fallback)
        {
            _logger.LogError(ex, "{Message}", fallback);
            var message = ex is InvalidOperationException ? ex.Message : fallback;
            return BadRequest(new { error = message });
        }

    }
}