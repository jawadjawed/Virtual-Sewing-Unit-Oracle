public class ModelOperationMappingDto
{
    public int MapId { get; set; }               // API layer: int
    public int ModelMasterId { get; set; }       // API layer: int
    public string ModelCode { get; set; } = null!;
    public string ModelName { get; set; } = null!;
    public int OperationId { get; set; }         // API layer: int
    public string OperationName { get; set; } = null!;
    public decimal? OperationSam { get; set; }
    public decimal? OperationRate { get; set; }
    public string? MachineName { get; set; }
    public int? SequenceOrder { get; set; }       // API layer: int
    public string? IsActive { get; set; }
    public string? CreatedDate { get; set; }
}