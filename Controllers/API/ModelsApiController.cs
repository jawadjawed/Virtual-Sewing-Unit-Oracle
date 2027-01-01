

//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Virtual_Sweing_Unit_Web_Based.Authorization;
//using Virtual_Sweing_Unit_Web_Based.Helpers;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
//using Virtual_Sweing_Unit_Web_Based.Services;
//using System.Linq;


//[Route("api/models")]
//[ApiController]
//[Authorize(Roles = "Admin,Operations, Efficiency")]
//public class ModelsApiController : ControllerBase
//{
//    private readonly IModelService _service;
//    private readonly ILogger<ModelsApiController> _logger;

//    public ModelsApiController(IModelService service, ILogger<ModelsApiController> logger)
//    {
//        _service = service;
//        _logger = logger;
//    }

//    // ---- Valid end reasons (used by the stop modal) ----
//    public static class EndAssignmentReasons
//    {
//        public const string ProductionCompleted = "Production Completed";
//        public const string QualityIssue = "Quality Issue";
//        public const string MaterialShortage = "Material Shortage";
//        public const string MachineBreakdown = "Machine Breakdown";
//        public const string PlanChange = "Plan Change";
//        public const string ModelChanged = "Model Changed";
//        public const string Other = "Other";

//        public static readonly string[] All =
//        {
//            ProductionCompleted, QualityIssue, MaterialShortage,
//            MachineBreakdown, PlanChange, ModelChanged, Other
//        };
//    }

//    [HttpGet("end-reasons")]
//    public IActionResult GetEndReasons() => Ok(EndAssignmentReasons.All);

//    // ---- Master models ----
//    [HttpGet("masters")]
//    public async Task<IActionResult> GetAllMasters()
//    {
//        var masters = await _service.GetAllMastersAsync();
//        return Ok(masters);
//    }

//    [HttpGet("masters/{id}")]
//    public async Task<IActionResult> GetMasterById(int id)
//    {
//        var master = await _service.GetMasterByIdAsync(id);
//        return master == null ? NotFound() : Ok(master);
//    }


//    [HttpGet("efficiency/available-details")]
//   // [HasPermission("Operations", "View")]
//    [HasAnyPermission("Operations:View", "Efficiency:View")]
//    public async Task<IActionResult> GetAvailableDetails(
//    [FromQuery] string date,
//    [FromQuery] string lineId)
//    {
//        try
//        {
//            if (string.IsNullOrWhiteSpace(date) || date.Length != 8 || !date.All(char.IsDigit))
//                return BadRequest(new { message = "Invalid date" });
//            if (string.IsNullOrWhiteSpace(lineId))
//                return BadRequest(new { message = "lineId is required" });

//            lineId = lineId.Trim();

//            var empId = User.FindFirst("EmpId")?.Value;
//            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
//            {
//                var allowedIds = await _service.GetLineIdsByNamesAsync(
//                    lineNumbers.Select(n => $"Line {n}").ToList());

//                if (allowedIds == null || !allowedIds.Select(x => x.Trim()).Contains(lineId))
//                    return Forbid();
//            }

//            var result = await _service.GetAvailableBundleDetailsAsync(date, lineId);
//            return Ok(result);
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Error fetching available induction details");
//            return StatusCode(500, "Error fetching available induction details");
//        }
//    }
//    [HttpPost("masters")]
//    [HasPermission("Operations", "Insert")]
//    public async Task<IActionResult> CreateMaster([FromBody] CreateModelMasterDto dto)
//    {
//        try
//        {
//            var created = await _service.CreateMasterAsync(dto);
//            return CreatedAtAction(nameof(GetMasterById), new { id = created.ModelMasterId }, created);
//        }
//        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
//        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
//    }

//    //[HttpPut("masters/{id}")]
//    //[HasPermission("Operations", "Update")]
//    //public async Task<IActionResult> UpdateMaster(int id, [FromBody] CreateModelMasterDto dto)
//    //{
//    //    try
//    //    {
//    //        var updated = await _service.UpdateMasterAsync(id, dto);
//    //        return Ok(updated);
//    //    }
//    //    catch (KeyNotFoundException ex)
//    //    {
//    //        return NotFound(new { message = ex.Message });
//    //    }
//    //    catch (InvalidOperationException ex)
//    //    {
//    //        return BadRequest(new { message = ex.Message });
//    //    }


//    [HttpPut("masters/{id}")]
//    [HasPermission("Operations", "Update")]
//    public async Task<IActionResult> UpdateMaster(int id, [FromBody] CreateModelMasterDto dto)
//    {
//        if (dto == null) return BadRequest(new { message = "Invalid request" });
//        try
//        {
//            var updated = await _service.UpdateMasterAsync(id, dto);
//            return Ok(updated);
//        }
//        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
//        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
//    }

//    [HttpDelete("masters/{id}")]
//    [HasPermission("Operations", "Delete")]
//    public async Task<IActionResult> DeleteMaster(int id)
//    {
//        try
//        {
//            await _service.DeleteMasterAsync(id);
//            return Ok(new { message = "Master model deleted successfully" });
//        }
//        catch (InvalidOperationException ex)
//        {
//            return BadRequest(new { message = ex.Message });
//        }
//        catch (KeyNotFoundException ex)
//        {
//            return NotFound(new { message = ex.Message });
//        }
//    }

//    // ---- Line assignments (all using the new service) ----

//    [HttpGet("assignments")]
//    public async Task<IActionResult> GetAllAssignments()
//    {
//        var assignments = await _service.GetAllAssignmentsAsync();
//        return Ok(assignments);
//    }

//    // Gets assignments for a specific line (used by your view maybe)
//    [HttpGet("lines/{lineId}/assignments")]
//    public async Task<IActionResult> GetLineAssignments(int lineId)
//    {
//        var all = await _service.GetAllAssignmentsAsync();
//        var lineAssignments = all.Where(a => a.LineId == lineId);
//        return Ok(lineAssignments);
//    }

//    // Gets the active assignment for a line (if any)
//    [HttpGet("lines/{lineId}/active")]
//    public async Task<IActionResult> GetActiveLineAssignment(int lineId)
//    {
//        var all = await _service.GetAllAssignmentsAsync();
//        var active = all.FirstOrDefault(a => a.LineId == lineId && a.IsActive);
//        return Ok(active); // returns null if none
//    }

//    [HttpPost("assign")]
//    [HasPermission("Operations", "Insert")]
//    public async Task<IActionResult> AssignModelToLine([FromBody] AssignModelToLineDto dto)
//    {
//        try
//        {
//            var assignment = await _service.AssignModelToLineAsync(dto);
//            return Ok(assignment);
//        }
//        catch (KeyNotFoundException ex)
//        {
//            return NotFound(new { message = ex.Message });
//        }
//        catch (InvalidOperationException ex)
//        {
//            return BadRequest(new { message = ex.Message });
//        }
//    }

//    [HttpPost("change")]
//    [HasPermission("Operations", "Update")]
//    public async Task<IActionResult> ChangeLineModel([FromBody] ChangeLineModelDto dto)
//    {
//        try
//        {
//            var assignment = await _service.ChangeLineModelAsync(dto);
//            return Ok(assignment);
//        }
//        catch (Exception ex)
//        {
//            return BadRequest(new { message = ex.Message });
//        }
//    }
//    [HttpGet("lines/filters")]
//    public async Task<IActionResult> GetLineFilters()
//    {
//        var werks = await _service.GetDistinctWerksAsync();
//        var floors = await _service.GetDistinctFloorIdsAsync();
//        return Ok(new { werks, floors });
//    }
//    [HttpPost("assignments/{assignmentId}/end")]
//    [HasPermission("Operations", "Update")]
//    public async Task<IActionResult> EndAssignment(int assignmentId, [FromBody] EndAssignmentDto? dto)
//    {
//        try
//        {
//            var reason = dto?.Reason?.Trim();

//            // Empty = quick end. Otherwise it's either a predefined reason or custom "Other" text.
//            if (!string.IsNullOrEmpty(reason) && reason.Length > 250)
//            {
//                return BadRequest(new { message = "Reason must be 250 characters or fewer" });
//            }

//            var assignment = await _service.EndAssignmentAsync(assignmentId, string.IsNullOrEmpty(reason) ? null : reason);
//            return Ok(assignment);
//        }
//        catch (KeyNotFoundException ex)
//        {
//            return NotFound(new { message = ex.Message });
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Error ending assignment");
//            return BadRequest(new { message = ex.Message });
//        }
//    }




//    [HttpGet("efficiency")]
//    //[HasPermission("Operations", "View")]

//    [HasAnyPermission("Operations:View", "Efficiency:View")]

//    public async Task<IActionResult> GetEfficiency(
//        [FromQuery] string date,
//        [FromQuery] string? werks,
//        [FromQuery] string? floorId,
//        [FromQuery] string? lineId)
//    {
//        try
//        {
//            var empId = User.FindFirst("EmpId")?.Value;

//            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
//            {
//                var restrictedLineNames = lineNumbers.Select(n => $"Line {n}").ToList();
//                var restrictedLineIds = await _service.GetLineIdsByNamesAsync(restrictedLineNames);

//                if (restrictedLineIds == null || !restrictedLineIds.Any())
//                {
//                    _logger.LogWarning("No LINE_IDs found for {LineNames} (EmpId {EmpId})",
//                        string.Join(", ", restrictedLineNames), empId);
//                    return NotFound();
//                }

//                // Force override — ignore whatever the client sent, regardless of intent
//                lineId = string.Join(",", restrictedLineIds);
//                werks = null;
//                floorId = null;
//            }

//            var result = await _service.GetEfficiencyAsync(date, werks, floorId, lineId);
//            return Ok(result);
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Error fetching efficiency data");
//            return StatusCode(500, "Error fetching efficiency data");
//        }



//    }


//    [HttpGet("efficiency/offline-details")]

//    //[HasPermission("Operations", "View")]
//    [HasAnyPermission("Operations:View", "Efficiency:View")]
//    public async Task<IActionResult> GetOfflineDetails(
//[FromQuery] string date,
//[FromQuery] string lineId)
//    {
//        try
//        {
//            if (string.IsNullOrWhiteSpace(date) || date.Length != 8 || !date.All(char.IsDigit))
//                return BadRequest(new { message = "Invalid date" });
//            if (string.IsNullOrWhiteSpace(lineId))
//                return BadRequest(new { message = "lineId is required" });

//            lineId = lineId.Trim();

//            var empId = User.FindFirst("EmpId")?.Value;
//            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
//            {
//                var allowedIds = await _service.GetLineIdsByNamesAsync(
//                    lineNumbers.Select(n => $"Line {n}").ToList());

//                if (allowedIds == null || !allowedIds.Select(x => x.Trim()).Contains(lineId))
//                    return Forbid();
//            }

//            var result = await _service.GetOfflineBundleDetailsAsync(date, lineId);
//            return Ok(result);
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Error fetching offline bundle details");
//            return StatusCode(500, "Error fetching offline bundle details");
//        }
//    }
//    public class EndAssignmentDto
//    {
//        public string? Reason { get; set; }
//    }
//}













using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Services;
using System.Linq;


[Route("api/models")]
[ApiController]
[Authorize(Roles = "Admin,Operations, Efficiency")]
public class ModelsApiController : ControllerBase
{
    private readonly IModelService _service;
    private readonly ILogger<ModelsApiController> _logger;

    public ModelsApiController(IModelService service, ILogger<ModelsApiController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // ---- Valid end reasons (used by the stop modal) ----
    public static class EndAssignmentReasons
    {
        public const string ProductionCompleted = "Production Completed";
        public const string QualityIssue = "Quality Issue";
        public const string MaterialShortage = "Material Shortage";
        public const string MachineBreakdown = "Machine Breakdown";
        public const string PlanChange = "Plan Change";
        public const string ModelChanged = "Model Changed";
        public const string Other = "Other";

        public static readonly string[] All =
        {
            ProductionCompleted, QualityIssue, MaterialShortage,
            MachineBreakdown, PlanChange, ModelChanged, Other
        };
    }
    [HttpGet("styles")]
    public async Task<IActionResult> GetStyles() => Ok(await _service.GetStylesAsync());
    [HttpGet("end-reasons")]
    public IActionResult GetEndReasons() => Ok(EndAssignmentReasons.All);

    // ---- Master models ----
    [HttpGet("masters")]
    public async Task<IActionResult> GetAllMasters()
    {
        var masters = await _service.GetAllMastersAsync();
        return Ok(masters);
    }

    [HttpGet("masters/{id}")]
    public async Task<IActionResult> GetMasterById(int id)
    {
        var master = await _service.GetMasterByIdAsync(id);
        return master == null ? NotFound() : Ok(master);
    }


    [HttpGet("efficiency/available-details")]
    // [HasPermission("Operations", "View")]
    [HasAnyPermission("Operations:View", "Efficiency:View")]
    public async Task<IActionResult> GetAvailableDetails(
    [FromQuery] string date,
    [FromQuery] string lineId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(date) || date.Length != 8 || !date.All(char.IsDigit))
                return BadRequest(new { message = "Invalid date" });
            if (string.IsNullOrWhiteSpace(lineId))
                return BadRequest(new { message = "lineId is required" });

            lineId = lineId.Trim();

            var empId = User.FindFirst("EmpId")?.Value;
            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
            {
                var allowedIds = await _service.GetLineIdsByNamesAsync(
                    lineNumbers.Select(n => $"Line {n}").ToList());

                if (allowedIds == null || !allowedIds.Select(x => x.Trim()).Contains(lineId))
                    return Forbid();
            }

            var result = await _service.GetAvailableBundleDetailsAsync(date, lineId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching available induction details");
            return StatusCode(500, "Error fetching available induction details");
        }
    }
    [HttpPost("masters")]
    [HasPermission("Operations", "Insert")]
    public async Task<IActionResult> CreateMaster([FromBody] CreateModelMasterDto dto)
    {
        try
        {
            var created = await _service.CreateMasterAsync(dto);
            return CreatedAtAction(nameof(GetMasterById), new { id = created.ModelMasterId }, created);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }




    [HttpPut("masters/{id}")]
    [HasPermission("Operations", "Update")]
    public async Task<IActionResult> UpdateMaster(int id, [FromBody] CreateModelMasterDto dto)
    {
        if (dto == null) return BadRequest(new { message = "Invalid request" });
        try
        {
            var updated = await _service.UpdateMasterAsync(id, dto);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpDelete("masters/{id}")]
    [HasPermission("Operations", "Delete")]
    public async Task<IActionResult> DeleteMaster(int id)
    {
        try
        {
            await _service.DeleteMasterAsync(id);
            return Ok(new { message = "Master model deleted successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // ---- Line assignments (all using the new service) ----

    [HttpGet("assignments")]
    public async Task<IActionResult> GetAllAssignments()
    {
        var assignments = await _service.GetAllAssignmentsAsync();
        return Ok(assignments);
    }

    // Gets assignments for a specific line (used by your view maybe)
    [HttpGet("lines/{lineId}/assignments")]
    public async Task<IActionResult> GetLineAssignments(int lineId)
    {
        var all = await _service.GetAllAssignmentsAsync();
        var lineAssignments = all.Where(a => a.LineId == lineId);
        return Ok(lineAssignments);
    }

    // Gets the active assignment for a line (if any)
    [HttpGet("lines/{lineId}/active")]
    public async Task<IActionResult> GetActiveLineAssignment(int lineId)
    {
        var all = await _service.GetAllAssignmentsAsync();
        var active = all.FirstOrDefault(a => a.LineId == lineId && a.IsActive);
        return Ok(active); // returns null if none
    }

    [HttpPost("assign")]
    [HasPermission("Operations", "Insert")]
    public async Task<IActionResult> AssignModelToLine([FromBody] AssignModelToLineDto dto)
    {
        try
        {
            var assignment = await _service.AssignModelToLineAsync(dto);
            return Ok(assignment);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("change")]
    [HasPermission("Operations", "Update")]
    public async Task<IActionResult> ChangeLineModel([FromBody] ChangeLineModelDto dto)
    {
        try
        {
            var assignment = await _service.ChangeLineModelAsync(dto);
            return Ok(assignment);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
    [HttpGet("lines/filters")]
    public async Task<IActionResult> GetLineFilters()
    {
        var werks = await _service.GetDistinctWerksAsync();
        var floors = await _service.GetDistinctFloorIdsAsync();
        return Ok(new { werks, floors });
    }
    [HttpPost("assignments/{assignmentId}/end")]
    [HasPermission("Operations", "Update")]
    public async Task<IActionResult> EndAssignment(int assignmentId, [FromBody] EndAssignmentDto? dto)
    {
        try
        {
            var reason = dto?.Reason;
            if (!string.IsNullOrEmpty(reason) && !EndAssignmentReasons.All.Contains(reason))
            {
                return BadRequest(new { message = "Invalid end reason" });
            }

            var assignment = await _service.EndAssignmentAsync(assignmentId, reason);
            return Ok(assignment);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ending assignment");
            return BadRequest(new { message = ex.Message });
        }
    }





    [HttpGet("efficiency")]
    //[HasPermission("Operations", "View")]

    [HasAnyPermission("Operations:View", "Efficiency:View")]

    public async Task<IActionResult> GetEfficiency(
        [FromQuery] string date,
        [FromQuery] string? werks,
        [FromQuery] string? floorId,
        [FromQuery] string? lineId)
    {
        try
        {
            var empId = User.FindFirst("EmpId")?.Value;

            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
            {
                var restrictedLineNames = lineNumbers.Select(n => $"Line {n}").ToList();
                var restrictedLineIds = await _service.GetLineIdsByNamesAsync(restrictedLineNames);

                if (restrictedLineIds == null || !restrictedLineIds.Any())
                {
                    _logger.LogWarning("No LINE_IDs found for {LineNames} (EmpId {EmpId})",
                        string.Join(", ", restrictedLineNames), empId);
                    return NotFound();
                }

                // Force override — ignore whatever the client sent, regardless of intent
                lineId = string.Join(",", restrictedLineIds);
                werks = null;
                floorId = null;
            }

            var result = await _service.GetEfficiencyAsync(date, werks, floorId, lineId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching efficiency data");
            return StatusCode(500, "Error fetching efficiency data");
        }



    }
    [HttpGet("efficiency/inline-details")]
    [HasAnyPermission("Operations:View", "Efficiency:View")]
    public async Task<IActionResult> GetInductionInlineDetails(
    [FromQuery] string date,
    [FromQuery] string lineId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(date) || date.Length != 8 || !date.All(char.IsDigit))
                return BadRequest(new { message = "Invalid date" });
            if (string.IsNullOrWhiteSpace(lineId))
                return BadRequest(new { message = "lineId is required" });

            lineId = lineId.Trim();

            var empId = User.FindFirst("EmpId")?.Value;
            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
            {
                var allowedIds = await _service.GetLineIdsByNamesAsync(
                    lineNumbers.Select(n => $"Line {n}").ToList());

                if (allowedIds == null || !allowedIds.Select(x => x.Trim()).Contains(lineId))
                    return Forbid();
            }

            var result = await _service.GetInductionInlineDetailsAsync(date, lineId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching induction inline details");
            return StatusCode(500, "Error fetching induction inline details");
        }
    }

    [HttpGet("efficiency/offline-details")]

    //[HasPermission("Operations", "View")]
    [HasAnyPermission("Operations:View", "Efficiency:View")]
    public async Task<IActionResult> GetOfflineDetails(
[FromQuery] string date,
[FromQuery] string lineId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(date) || date.Length != 8 || !date.All(char.IsDigit))
                return BadRequest(new { message = "Invalid date" });
            if (string.IsNullOrWhiteSpace(lineId))
                return BadRequest(new { message = "lineId is required" });

            lineId = lineId.Trim();

            var empId = User.FindFirst("EmpId")?.Value;
            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(empId, out var lineNumbers))
            {
                var allowedIds = await _service.GetLineIdsByNamesAsync(
                    lineNumbers.Select(n => $"Line {n}").ToList());

                if (allowedIds == null || !allowedIds.Select(x => x.Trim()).Contains(lineId))
                    return Forbid();
            }

            var result = await _service.GetOfflineBundleDetailsAsync(date, lineId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching offline bundle details");
            return StatusCode(500, "Error fetching offline bundle details");
        }
    }
    [HttpGet("efficiency/wip-offline-details")]
    [HasAnyPermission("Operations:View", "Efficiency:View")]
    public async Task<IActionResult> GetWipOfflineDetails(
    [FromQuery] string date,
    [FromQuery] string lineId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(date) ||
                date.Length != 8 ||
                !date.All(char.IsDigit))
                return BadRequest(new { message = "Invalid date" });

            if (string.IsNullOrWhiteSpace(lineId))
                return BadRequest(new { message = "lineId is required" });

            lineId = lineId.Trim();

            var empId = User.FindFirst("EmpId")?.Value;

            if (EmployeeLineAccessHelper.TryGetRestrictedLineNumbers(
                empId, out var lineNumbers))
            {
                var allowedIds = await _service.GetLineIdsByNamesAsync(
                    lineNumbers.Select(n => $"Line {n}").ToList());

                if (allowedIds == null ||
                    !allowedIds.Select(x => x.Trim()).Contains(lineId))
                    return Forbid();
            }


            var result = await _service.GetWipOfflineBundleDetailsAsync(
                date, lineId);

            return Ok(result);

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching WIP offline bundle details");
            return StatusCode(500, "Error fetching WIP offline bundle details");
        }
    }
    public class EndAssignmentDto
    {
        public string? Reason { get; set; }
    }
}