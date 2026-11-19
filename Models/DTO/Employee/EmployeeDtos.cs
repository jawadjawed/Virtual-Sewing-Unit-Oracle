// Models/DTO/Employee/EmployeeDtos.cs
using System.Text.Json.Serialization;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee
{
    public class EmployeeDto
    {
        public string EmpId { get; set; }
        public string EmpName { get; set; }
        //public string EmpDesignation { get; set; }
        //public string EmpDept { get; set; }
        //public string EmpStatus { get; set; }
        //public string EmpCellNo { get; set; }
        //public string EmpGender { get; set; }
        //public string EmpVendor { get; set; }
    }

    public class EmployeeScanDto
    {
        public long ScanId { get; set; }
        public string EmpId { get; set; }
        public string EmpName { get; set; }
        public int? MachineId { get; set; }
        public string MachineTagNo { get; set; }
        public string MachineModel { get; set; }
        public int? OperationId { get; set; }
        public string OperationName { get; set; }
        public decimal? OperationSam { get; set; }
        public int? ModelId { get; set; }
        public string ModelDescription { get; set; }
        public int? LineId { get; set; }
        public string LineName { get; set; }
        public DateTime? ScanInTime { get; set; }
        public DateTime? ScanOutTime { get; set; }
        [JsonPropertyName("scanStatus")]
        public string ScanStatus { get; set; }
        [JsonPropertyName("durationMinutes")]
        public decimal? DurationMinutes { get; set; }  // ← Frontend expects this!
       // Exclude from JSON to avoid confusion
       public string? IsAddMch { get; set; }
    }

    public class ScanRequestDto
    {
        public string EmpBarcode { get; set; }
        public string MachineBarcode { get; set; }
    }

    public class ScanResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string Action { get; set; }
        public EmployeeScanDto ScanData { get; set; }
    }

    public class ActiveScanDto
    {
        public long ScanId { get; set; }
        public string EmpId { get; set; }
        public string EmpName { get; set; }
        public string MachineTagNo { get; set; }
        public string OperationName { get; set; }
        public string ModelDescription { get; set; }
        public string LineName { get; set; }
        public DateTime ScanInTime { get; set; }
        public int DurationMinutes { get; set; }
    }
}