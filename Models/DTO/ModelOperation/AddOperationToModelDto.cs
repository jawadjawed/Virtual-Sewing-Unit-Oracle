public class AddOperationToModelDto
{
    public string ModelMasterId { get; set; } = null!;  // ← string for repository
    public string OperationId { get; set; } = null!;    // ← string for repository
    public int SequenceOrder { get; set; }              // int input, converted to string in repo
    public decimal? OperationRate { get; set; }
}