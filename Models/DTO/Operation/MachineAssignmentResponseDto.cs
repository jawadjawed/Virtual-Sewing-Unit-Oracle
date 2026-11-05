namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
{
    public class MachineAssignmentResponseDto
    {
        public int OperationId { get; set; }
        public string OperationName { get; set; } = null!;
        public string? PreviousMachine { get; set; }
        public string? CurrentMachine { get; set; }
        public string Status { get; set; } = null!; // RELEASED, ASSIGNED, REASSIGNED
        public DateTime Timestamp { get; set; }
        public string? Duration { get; set; } // e.g., "2h 30m" if released
    }
}
