using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Authorization;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;

[ApiController]
[Route("api/employees")]
[Authorize(Roles = "Admin,Scanner")]
public class EmployeeApiController : ControllerBase
{
    private readonly IEmployeeService _employeeService;
    private readonly ILogger<EmployeeApiController> _logger;
    private readonly SapHanaConnectionFactory _connectionFactory;

    public EmployeeApiController(SapHanaConnectionFactory connectionFactory,IEmployeeService employeeService, ILogger<EmployeeApiController> logger)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _employeeService = employeeService;
        _logger = logger;
    }
    [HttpPost("scan-in-test")]
    public async Task<IActionResult> ScanInTest([FromBody] ScanRequestDto request)
    {
        _logger.LogInformation("TEST SCAN IN: Emp={Emp}, Machine={Machine}", request?.EmpBarcode, request?.MachineBarcode);

        if (request == null)
            return BadRequest(new { success = false, message = "Request is null" });

        if (string.IsNullOrWhiteSpace(request.EmpBarcode))
            return BadRequest(new { success = false, message = "Employee barcode empty" });

        if (string.IsNullOrWhiteSpace(request.MachineBarcode))
            return BadRequest(new { success = false, message = "Machine barcode empty" });
        
        // Check employee exists
        var emp = await _employeeService.GetEmployeeByIdAsync(request.EmpBarcode);
        if (emp == null)
            return BadRequest(new { success = false, message = $"Employee not found: {request.EmpBarcode}" });

        // Check machine parsing
        if (!int.TryParse(request.MachineBarcode, out int machineId))
            return BadRequest(new { success = false, message = $"Invalid machine ID format: {request.MachineBarcode}" });

        // Check active scan
        var active = await _employeeService.GetActiveScanAsync(request.EmpBarcode);
        if (active != null)
            return BadRequest(new { success = false, message = $"Already active on machine {active.MachineTagNo}", scanData = active });

        return Ok(new { success = true, message = "Pre-checks passed", employee = emp.EmpName, machineId });
    }
    [HttpGet("scan/history/all")]
    public async Task<ActionResult<IEnumerable<EmployeeScanDto>>> GetAllScanHistory(
    [FromQuery] DateTime? fromDate,
    [FromQuery] DateTime? toDate)
    {///api/employees/scan/history/all
        try
        {
            // Get all scan history across all employees
            var history = await _employeeService.GetAllScanHistoryAsync(fromDate, toDate);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all scan history");
            return StatusCode(500, new { message = "Error retrieving scan history", error = ex.Message });
        }
    }
   
    [HttpPost("scan-in")]
    [HasPermission("Scanner", "Insert")]
    
    public async Task<ActionResult<ScanResponseDto>> ScanIn([FromBody] ScanRequestDto request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.EmpBarcode) || string.IsNullOrWhiteSpace(request.MachineBarcode))
        {
            return BadRequest(new ScanResponseDto
            {
                Success = false,
                Message = "Both Employee and Machine barcodes are required",
                Action = "SCAN_IN"
            });
        }

        // MachineBarcode is now the TAG number, not ID
        var result = await _employeeService.ProcessScanInAsync(request.EmpBarcode, request.MachineBarcode);

        if (result.Success)
            return Ok(result);

        return BadRequest(result);
    }

    // SCAN OUT endpoint
    //[HttpPost("scan-out")]
    //public async Task<ActionResult<ScanResponseDto>> ScanOut([FromBody] ScanRequestDto request)
    //{
    //    if (request == null || string.IsNullOrWhiteSpace(request.EmpBarcode) || string.IsNullOrWhiteSpace(request.MachineBarcode))
    //    {
    //        return BadRequest(new ScanResponseDto
    //        {
    //            Success = false,
    //            Message = "Both Employee and Machine barcodes are required",
    //            Action = "SCAN_OUT"
    //        });
    //    }

    //    var result = await _employeeService.ProcessScanOutAsync(request.EmpBarcode, request.MachineBarcode);

    //    if (result.Success)
    //        return Ok(result);

    //    return BadRequest(result);
    //}
    [HttpPost("scan-out")]
    [HasPermission("Scanner", "Update")]
    public async Task<ActionResult<ScanResponseDto>> ScanOut([FromBody] ScanRequestDto request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.EmpBarcode) || string.IsNullOrWhiteSpace(request.MachineBarcode))
        {
            return BadRequest(new ScanResponseDto
            {
                Success = false,
                Message = "Both Employee and Machine barcodes are required",
                Action = "SCAN_OUT"
            });
        }

        // MachineBarcode is now the TAG number
        var result = await _employeeService.ProcessScanOutAsync(request.EmpBarcode, request.MachineBarcode);

        if (result.Success)
            return Ok(result);

        return BadRequest(result);
    }
    [HttpPost("scan-test")]
    public async Task<IActionResult> TestScan([FromBody] ScanRequestDto request)
    {
        _logger.LogInformation("Test scan - Emp: {Emp}, MachineTag: {Tag}", request?.EmpBarcode, request?.MachineBarcode);

        // Verify machine tag exists
        var machineId = await _employeeService.GetMachineIdByTagNoAsync(request.MachineBarcode);

        return Ok(new
        {
            received = request,
            machineId = machineId,
            message = "Tag-based scan test",
            note = "MachineBarcode field now contains TAG number, not ID"
        });
    }
    // Get active scan for employee (for Scan Out view verification)
    [HttpGet("{empId}/active-scan")]
    public async Task<ActionResult<EmployeeScanDto>> GetActiveScan(string empId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(empId))
                return BadRequest(new { message = "Employee ID required" });

            var scan = await _employeeService.GetActiveScanAsync(empId);

            if (scan == null)
                return NotFound(new { message = "No active scan found" });

            return Ok(scan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active scan for {EmpId}", empId);
            return StatusCode(500, new { message = "Error retrieving active scan" });
        }
    }

    // Existing endpoints...
   

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmployeeDto>>> GetAll()
    {
        try
        {
            var employees = await _employeeService.GetAllEmployeesAsync();
            return Ok(employees);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all employees");
            return StatusCode(500, new { message = "Error retrieving employees", error = ex.Message });
        }
    }

    [HttpGet("{empId}")]
    public async Task<ActionResult<EmployeeDto>> GetById(string empId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(empId))
                return BadRequest(new { message = "Employee ID is required" });

            var x = await _employeeService.GetEmployeeByIdAsync(empId);
            if (x == null)
                return NotFound(new { message = "Employee not found" });

            return Ok(x);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving employee {EmpId}", empId);
            return StatusCode(500, new { message = "Error retrieving employee", error = ex.Message });
        }
    }

    [HttpGet("scan/active")]
    public async Task<ActionResult<IEnumerable<ActiveScanDto>>> GetActiveScans()
    {
        try
        {
            var scans = await _employeeService.GetAllActiveScansAsync();
            return Ok(scans);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active scans");
            return StatusCode(500, new { message = "Error retrieving active scans", error = ex.Message });
        }
    }
    [HttpGet("scan/history/test")]
    public IActionResult TestHistoryApi()
    {
        return Ok(new
        {
            message = "History API is working!",
            timestamp = DateTime.UtcNow,
            controller = "EmployeeApiController",
            hasService = _employeeService != null
        });
    }
    [HttpGet("machine/{tagNo}")]
    public async Task<IActionResult> GetMachineByTag(string tagNo)
    {
        var machine = await _employeeService.GetMachineIdByTagNoAsync(tagNo);
        if (machine == null) return NotFound();
        return Ok(machine);
    }


    // In EmployeeApiController.cs
    [HttpGet("debug/active-scan/{empId}")]
    public async Task<IActionResult> DebugActiveScan(string empId)
    {
        try
        {
            // Direct ADO.NET test - bypass Dapper
            using var conn = _connectionFactory.CreateConnection();
            await conn.OpenAsync();

            const string testSql = @"SELECT emp_id, scan_id, scan_in_time 
                                FROM saphanadb.zpp_vs_emp_scnlg 
                                WHERE emp_id = :empId 
                                  AND (scan_out_time IS NULL OR scan_out_time = 0)
                                LIMIT 1";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = testSql;
            var param = cmd.CreateParameter();
            param.ParameterName = "empId";
            param.Value = empId;
            cmd.Parameters.Add(param);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return Ok(new
                {
                    found = true,
                    emp_id = reader["emp_id"],
                    scan_id = reader["scan_id"],
                    scan_in_time = reader["scan_in_time"]
                });
            }
            return Ok(new { found = false, message = "No active scan in DB" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message, type = ex.GetType().Name });
        }
    }

    [HttpGet("scan/history/current")]
    public async Task<ActionResult<IEnumerable<EmployeeScanDto>>> GetAllCurrentScanHistory(
    [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        try { return Ok(await _employeeService.GetAllCurrentScanHistoryAsync(fromDate, toDate)); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving current scan history");
            return StatusCode(500, new { message = "Error retrieving scan history", error = ex.Message });
        }
    }

    [HttpGet("{empId}/history/current")]
    public async Task<ActionResult<IEnumerable<EmployeeScanDto>>> GetCurrentHistory(
        string empId, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(empId)) return BadRequest(new { message = "Employee ID is required" });
            return Ok(await _employeeService.GetCurrentEmployeeHistoryAsync(empId, fromDate, toDate));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving current scan history for {EmpId}", empId);
            return StatusCode(500, new { message = "Error retrieving history", error = ex.Message });
        }
    }

    [HttpGet("{empId}/history")]
    public async Task<ActionResult<IEnumerable<EmployeeScanDto>>> GetHistory(
        string empId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(empId))
                return BadRequest(new { message = "Employee ID is required" });

            var history = await _employeeService.GetEmployeeHistoryAsync(empId, fromDate, toDate);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving scan history for employee: {EmpId}", empId);
            return StatusCode(500, new { message = "Error retrieving history", error = ex.Message });
        }
    }
}

public class ScanRequestDto
{
    [System.Text.Json.Serialization.JsonPropertyName("empBarcode")]
    public string EmpBarcode { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("machineBarcode")]
    public string MachineBarcode { get; set; } = string.Empty;
}