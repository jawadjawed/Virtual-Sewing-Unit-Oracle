// Models/DTO/MachineOperationHistoryDtos.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    // Shortened property names to match Oracle columns
    public record MachineOperationHistoryDto(
        int HistoryId,
        int MachineId,
        string MachineTagno,
        string MachineName,
        string MachineModel,
        int OperationId,
        string OpName,          // Changed from OperationName
        decimal? OperationSam,
        DateTime AssignedDt,    // Changed from AssignedDate
        DateTime? UnassignedDt, // Changed from UnassignedDate
        bool IsCurrent,
        string? AssignedBy,
        string? UnassignedBy,
        string? Notes,
        TimeSpan? Duration
    );

    public class MachineOperationHistoryFilterDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int? MachineId { get; set; }
        public int? OperationId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool? IsCurrent { get; set; }
        public string? SearchTerm { get; set; }
        public string? SortBy { get; set; } = "AssignedDt"; // Updated
        public bool SortDescending { get; set; } = true;
    }

    public class MachineOperationSummaryDto
    {
        public int MachineId { get; set; }
        public string MachineTagno { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public int TotalOperations { get; set; }
        public int CurrentOperations { get; set; }
        public DateTime? FirstAssigned { get; set; }
        public DateTime? LastAssigned { get; set; }
        public TimeSpan? TotalActiveDuration { get; set; }
    }
}