
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;

namespace Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces
{
    public interface IEmployeeRepository
    {
        // =====================================================================
        // 🔹 EMPLOYEE METHODS (FLOWHCM_EMPLOYEE)
        // =====================================================================

        /// <summary>
        /// Gets machine ID from tag number.
        /// Returns int? to match DTO expectations (internally converts NVARCHAR string → int).
        /// </summary>
        Task<string?> GetMachineIdByTagNoAsync(string machineTagNo);

        Task<EmployeeDto> GetByIdAsync(string empId);
        Task<IEnumerable<EmployeeDto>> GetAllAsync();
        Task<IEnumerable<EmployeeDto>> SearchAsync(string searchTerm);

        // =====================================================================
        // 🔹 SCAN HISTORY METHODS (zpp_vs_emp_scnlg)
        // =====================================================================

        Task<IEnumerable<EmployeeScanDto>> GetAllScanHistoryAsync(DateTime? fromDate, DateTime? toDate);

        // =====================================================================
        // 🔹 SCAN OPERATIONS - Parameters match DTO types (long/int), internal conversion to string
        // =====================================================================

        Task<EmployeeScanDto> CreateScanAsync(string empId, string machineTagNo);
        Task<EmployeeScanDto> CompleteScanByTagNoAsync(string empId, string machineTagNo);

        /// <summary>
        /// Gets scan by ID. Parameter is long (DTO type), converted to string internally for SAP HANA NVARCHAR.
        /// </summary>
        Task<EmployeeScanDto> GetScanByIdAsync(string scanId);

        Task<IEnumerable<ActiveScanDto>> GetAllActiveScansAsync();

        /// <summary>
        /// Completes scan by ID. Parameter is long (DTO type), converted to string internally.
        /// </summary>
        Task<EmployeeScanDto> CompleteScanAsync(string scanId);
        Task<EmployeeScanDto> AutoReopenLastScanForMachineAsync(string machineId, string operationId);

        Task<IEnumerable<EmployeeScanDto>> GetScanHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate);
        Task<EmployeeScanDto> GetActiveScanWithDetailsAsync(string empId);


        Task<int> TransferActiveScansForMachineAsync(string machineId, string? newOperationId);

        Task<IEnumerable<EmployeeScanDto>> GetAllCurrentScanHistoryAsync(DateTime? fromDate, DateTime? toDate);

        Task<IEnumerable<EmployeeScanDto>> GetCurrentScanHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate);

    }
}