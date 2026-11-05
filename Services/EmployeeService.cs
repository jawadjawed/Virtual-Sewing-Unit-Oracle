using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _repository;
    private readonly ILogger<EmployeeService> _logger;

    public EmployeeService(IEmployeeRepository repository, ILogger<EmployeeService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    // SCAN IN using Machine Tag


    public async Task<int> TransferActiveScansForMachineAsync(string machineId, string? newOperationId)
    => await _repository.TransferActiveScansForMachineAsync(machineId, newOperationId);
    public async Task<ScanResponseDto> ProcessScanInAsync(string empBarcode, string machineTagNo)
    {
        try
        {
            _logger.LogInformation("Processing SCAN IN for Employee={Emp}, MachineTag={MachineTag}", empBarcode, machineTagNo);

            // 1. Validate employee exists
            var employee = await _repository.GetByIdAsync(empBarcode);
            if (employee == null)
            {
                return new ScanResponseDto
                {
                    Success = false,
                    Message = $"Employee not found: {empBarcode}",
                    Action = "SCAN_IN"
                };
            }

            // 2. Check if employee already has active scan
            var existingScan = await _repository.GetActiveScanWithDetailsAsync(empBarcode);
            if (existingScan != null)
            {
                return new ScanResponseDto
                {
                    Success = false,
                    Message = $"Employee already has active session on machine {existingScan.MachineTagNo}. Please scan out first.",
                    Action = "SCAN_IN",
                    ScanData = existingScan
                };
            }

            // 3. Create new scan record using tag number (repository handles machine tag → ID conversion)
            var newScan = await _repository.CreateScanAsync(empBarcode, machineTagNo);

            return new ScanResponseDto
            {
                Success = true,
                Message = "Scan in successful. Work session started.",
                Action = "SCAN_IN",
                ScanData = newScan
            };
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Business rule violation in Scan In");
            return new ScanResponseDto { Success = false, Message = ex.Message, Action = "SCAN_IN" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ProcessScanInAsync");
            return new ScanResponseDto { Success = false, Message = $"System error: {ex.Message}", Action = "SCAN_IN" };
        }
    }
    // In EmployeeService


    public async Task<string?> GetMachineIdByTagNoAsync(string machineTagNo)
    {
        return await _repository.GetMachineIdByTagNoAsync(machineTagNo);
    }
    // SCAN OUT using Machine Tag






    public async Task<IEnumerable<EmployeeScanDto>> GetAllCurrentScanHistoryAsync(DateTime? fromDate, DateTime? toDate)
    => await _repository.GetAllCurrentScanHistoryAsync(fromDate, toDate);

    public async Task<IEnumerable<EmployeeScanDto>> GetCurrentEmployeeHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate)
        => await _repository.GetCurrentScanHistoryAsync(empId, fromDate, toDate);
    public async Task<ScanResponseDto> ProcessScanOutAsync(string empBarcode, string machineTagNo)
    {
        try
        {
            _logger.LogInformation("Processing SCAN OUT for Employee={Emp}, MachineTag={MachineTag}", empBarcode, machineTagNo);

            // 1. Validate employee exists
            var employee = await _repository.GetByIdAsync(empBarcode);
            if (employee == null)
            {
                return new ScanResponseDto
                {
                    Success = false,
                    Message = $"Employee not found: {empBarcode}",
                    Action = "SCAN_OUT"
                };
            }

            // 2. Get active scan with details
            var activeScan = await _repository.GetActiveScanWithDetailsAsync(empBarcode);
            if (activeScan == null)
            {
                return new ScanResponseDto
                {
                    Success = false,
                    Message = "No active session found for this employee. Please scan in first.",
                    Action = "SCAN_OUT"
                };
            }

            // 3. Validate machine tag matches the active session
            if (!string.Equals(activeScan.MachineTagNo, machineTagNo, StringComparison.OrdinalIgnoreCase))
            {
                return new ScanResponseDto
                {
                    Success = false,
                    Message = $"Machine mismatch! You are checked in on {activeScan.MachineTagNo}, not {machineTagNo}.",
                    Action = "SCAN_OUT",
                    ScanData = activeScan
                };
            }

            // 4. Complete the scan using the scan ID from active scan
            var completedScan = await _repository.CompleteScanAsync(activeScan.ScanId.ToString());

            return new ScanResponseDto
            {
                Success = true,
                Message = $"Scan out successful. Session duration: {completedScan.DurationMinutes}",
                Action = "SCAN_OUT",
                ScanData = completedScan
            };
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Business rule violation in Scan Out");
            return new ScanResponseDto
            {
                Success = false,
                Message = ex.Message,
                Action = "SCAN_OUT"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ProcessScanOutAsync");
            return new ScanResponseDto
            {
                Success = false,
                Message = $"System error: {ex.Message}",
                Action = "SCAN_OUT"
            };
        }
    }

    // Other methods remain the same...
    public async Task<EmployeeScanDto> GetActiveScanAsync(string empId)
    {
        return await _repository.GetActiveScanWithDetailsAsync(empId);
    }

    public async Task<IEnumerable<ActiveScanDto>> GetAllActiveScansAsync()
    {
        return await _repository.GetAllActiveScansAsync();
    }

    public async Task<IEnumerable<EmployeeScanDto>> GetEmployeeHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate)
    {
        return await _repository.GetScanHistoryAsync(empId, fromDate, toDate);
    }

    public async Task<IEnumerable<EmployeeScanDto>> GetAllScanHistoryAsync(DateTime? fromDate, DateTime? toDate)
    {
        return await _repository.GetAllScanHistoryAsync(fromDate, toDate);
    }
    public async Task<IEnumerable<EmployeeDto>> SearchEmployeesAsync(string searchTerm)
    => await _repository.SearchAsync(searchTerm);

    public async Task<EmployeeDto> GetEmployeeByIdAsync(string empId)
        => await _repository.GetByIdAsync(empId);

    public async Task<IEnumerable<EmployeeDto>> GetAllEmployeesAsync()
        => await _repository.GetAllAsync();
    public async Task<EmployeeScanDto> AutoReopenLastScanForMachineAsync(string machineId, string operationId)
    => await _repository.AutoReopenLastScanForMachineAsync(machineId, operationId);
    private string FormatDuration(int? minutes)
    {
        if (!minutes.HasValue) return "0m";
        var hrs = minutes.Value / 60;
        var mins = minutes.Value % 60;
        return hrs > 0 ? $"{hrs}h {mins}m" : $"{mins}m";
    }
}