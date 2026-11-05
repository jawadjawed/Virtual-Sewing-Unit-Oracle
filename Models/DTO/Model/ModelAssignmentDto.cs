public class ModelAssignmentDto
{
    public int AssignmentId { get; set; }        // API layer: int
    public int ModelMasterId { get; set; }       // API layer: int
    public string ModelCode { get; set; } = null!;
    public string ModelName { get; set; } = null!;
    public int LineId { get; set; }              // API layer: int (maps to OperationId internally)
    public string LineName { get; set; } = null!; // Maps to OperationName internally
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string? IsActive { get; set; }
    public string? EndReason { get; set; }
}