// Models/DTO/LineMonitor/LineMonitorDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor
{
    public class LineMonitorResponseDto
    {
        public List<LineDto> Lines { get; set; } = new();
        public int TotalMachines { get; set; }
        public int ActiveMachines { get; set; }
        public int RunningMachines { get; set; }
        public int ClosedMachines { get; set; }
    }

    public class LineDto
    {
        public int LineId { get; set; }
        public string LineName { get; set; }
        public int ActiveCount { get; set; }
        public decimal AvgEfficiency { get; set; }
        public List<MachineCardDto> Machines { get; set; } = new();
        public List<string> Models { get; set; } = new();
        public string ModelName { get; set; } = string.Empty;
    }

    public class MachineCardDto
    {
        public string MachineTagNo { get; set; }
        public string MachineType { get; set; }
        public string OperationName { get; set; }
        public string MachineModel { get; set; }
        public string EmpId { get; set; }
        public DateTime? ScanInTime { get; set; }
        public DateTime? ScanOutTime { get; set; }
        public string ScanStatus { get; set; }
        public int? DurationMinutes { get; set; }
        public int? PiecesCount { get; set; }
        public int? EfficiencyPercentage { get; set; }
        public string OperatorImageUrl { get; set; }

        public List<string> SkillMatrix { get; set; } = new();
        public string? IsAddMch { get; set; }
    }
}
