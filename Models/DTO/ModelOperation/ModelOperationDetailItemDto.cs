namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation
{
    public class ModelOperationDetailItemDto
    {
        public int MapId { get; set; }
        public int OperationId { get; set; }
        public string OperationName { get; set; } = null!;
        public decimal? OperationSam { get; set; }
        public decimal? OperationRate { get; set; }
        public string? MachineName { get; set; }
        public int SequenceOrder { get; set; }
        public string? IsActive { get; set; }
    }
}
