// Models/DTO/Machine/MachineLineStatusDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine
{
    /// <summary>
    /// Per-machine status row (drill-down / detail view).
    /// </summary>
    public class MachineLineStatusDto
    {
        public string MachineId { get; set; }
        public string MachineTagNo { get; set; }
        public string MachineModel { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }
        public string BrandName { get; set; } = string.Empty;
        public string MachineTypeName { get; set; } = string.Empty;
        public string OperationId { get; set; }
        public string OperationName { get; set; }
        public string Status { get; set; }   // RUNNING | INACTIVE | CLOSED
    }

    /// <summary>
    /// Line-wise aggregated counts (dashboard summary view).
    /// </summary>
    public class LineMachineSummaryDto
    {
        public string LineId { get; set; }
        public string LineName { get; set; }
        public int RunningCount { get; set; }
        public int InactiveCount { get; set; }
        public int ClosedCount { get; set; }
        public int TotalCount { get; set; }
    }
}