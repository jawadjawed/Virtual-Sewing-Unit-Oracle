namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
{
    public class MachineAssignmentRequestDto
    {
        public int OperationId { get; set; }
        public int? MachineId { get; set; } // null means release
        public int? LineId { get; set; } // optional - for line-specific assignment
        public int? ModelMasterId { get; set; } // optional - for model context
        public string? Notes { get; set; }
        public string? PerformedBy { get; set; }
        
    }
}
