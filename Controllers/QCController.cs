// Controllers/QCController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;

using Virtual_Sweing_Unit_Web_Based.Services;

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

        public QCController(QCRepository qcRepo,QCService service, ILogger<QCController> logger)
        {
            _qcRepo = qcRepo;
            _service = service;
            _logger = logger;
        }

        [HttpGet("/QC/View")]
        public async Task<IActionResult> ViewQc(string bndId)
        {
            var bundle = await _qcRepo.GetBundleDetailsAsync(bndId);
            if (bundle == null) return NotFound("Bundle not found.");

            var inspId = await _qcRepo.GetLatestInspectionIdAsync(bndId);
            if (inspId == null)
                return NotFound("No inspection found for this bundle.");

            var pieces = await _qcRepo.GetPiecesByInspectionAsync(inspId,bundle.LineId);

            var model = new ViewQcViewModel
            {
                Bundle = bundle,
                InspectionId = inspId,
                Pieces = pieces
            };
            return View(model);
        }


        [HttpGet("barcode/{bndId}")]
        public async Task<ActionResult<BarcodeDetailsDto>> GetBarcodeDetails(string bndId)
        {
            try
            {
                var result = await _service.ScanBarcodeAsync(bndId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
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

            // Map to PieceEditDto, adding status (if you stored it in the faults, take the first status, else default)
            var editPieces = pieces.Select(p => new PieceEditDto
            {
                InspieceId = p.InspieceId,
                PieceNo = p.PieceNo,
                Status = p.Faults?.FirstOrDefault()?.Status ?? "A",  // default OK
                Faults = p.Faults ?? new List<FaultAssignmentDto>()
            }).ToList();

            var model = new EditQcViewModel
            {
                BndId = bndId,
                InspId = inspId,
                Tpcs = bundle.Tpcs,
                ActualPcs = actualPcs,
                LineId = bundle.LineId,
                Bundle = bundle,
                Pieces = editPieces
            };
            return View(model);
        }

        [HttpPost("/QC/Edit")]
        [HasPermission("QC Checker", "Update")]
        public async Task<IActionResult> EditQc([FromForm]EditQcViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Update actual pieces count
            await _qcRepo.UpdateInspectionActualPcsAsync(model.InspId, model.ActualPcs);

            // Update piece statuses
            foreach (var piece in model.Pieces)
            {
                if (!string.IsNullOrEmpty(piece.Status))
                {
                    await _qcRepo.UpdatePieceFaultStatusAsync(piece.InspieceId, piece.Status);
                }
            }

            // Redirect back to the cut paper detail page
            var bundle = await _qcRepo.GetBundleDetailsAsync(model.BndId);
            return Redirect($"/Tally/CutPaperDetail?rngId={bundle.RngId}");
        }
        [HttpPost("inspection")]
        [HasPermission("QC Checker", "Insert")]
        public async Task<ActionResult<InspectionDto>> CreateInspection([FromBody] InspectionCreateDto dto)
        {
            try
            {
                var result = await _service.CreateInspectionAsync(dto.BndId, dto.ActualPcs);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("inspection/{inspId}/pieces")]
        public async Task<ActionResult<List<PieceDto>>> GetPieces(string inspId, [FromQuery] string lineId)
        {
            return Ok(await _service.GetPiecesAsync(inspId,lineId));
        }

        [HttpPost("fault")]
        public async Task<IActionResult> AssignFault([FromBody] FaultAssignRequest request)
        {
            try
            {
                await _service.AssignFaultAsync(request);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("faults")]
        public async Task<ActionResult<List<FaultDto>>> GetFaults()
        {
            return Ok(await _service.GetFaultsAsync());
        }

        [HttpGet("operations/{lineId}")]
        public async Task<ActionResult<List<OperationDto>>> GetOperations(string lineId)
        {
            return Ok(await _service.GetOperationsAsync(lineId));
        }
    
        [HttpGet("employee")]
        public async Task<ActionResult<EmployeeDto>> GetEmployee(string lineId, string operationId)
        {
            var emp = await _service.GetEmployeeAsync(lineId, operationId);
            if (emp == null)
                return Ok(new EmployeeDto { EmployeeId = "N/A", EmployeeName = "Unknown" });
            return Ok(emp);
        }

        // Main page view
        [HttpGet("")]
        public IActionResult Index()
        {
            return View();
        }
    }
}