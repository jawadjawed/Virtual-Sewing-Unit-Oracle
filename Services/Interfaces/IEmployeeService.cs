using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;

public interface IEmployeeService
{
    Task<IEnumerable<EmployeeDto>> SearchEmployeesAsync(string searchTerm);
    Task<EmployeeDto> GetEmployeeByIdAsync(string empId);
    Task<IEnumerable<EmployeeDto>> GetAllEmployeesAsync();
    public Task<int> TransferActiveScansForMachineAsync(string machineId, string? newOperationId);
    Task<ScanResponseDto> ProcessScanInAsync(string empBarcode, string machineTagNo);
    Task<ScanResponseDto> ProcessScanOutAsync(string empBarcode, string machineTagNo);
    Task<EmployeeScanDto> GetActiveScanAsync(string empId);
    Task<IEnumerable<ActiveScanDto>> GetAllActiveScansAsync();
    Task<IEnumerable<EmployeeScanDto>> GetEmployeeHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate);
    Task<IEnumerable<EmployeeScanDto>> GetAllScanHistoryAsync(DateTime? fromDate, DateTime? toDate);
    Task<string?> GetMachineIdByTagNoAsync(string machineTagNo);
    Task<EmployeeScanDto> AutoReopenLastScanForMachineAsync(string machineId, string operationId);

    Task<IEnumerable<EmployeeScanDto>> GetAllCurrentScanHistoryAsync(DateTime? fromDate, DateTime? toDate);
    Task<IEnumerable<EmployeeScanDto>> GetCurrentEmployeeHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate);
}