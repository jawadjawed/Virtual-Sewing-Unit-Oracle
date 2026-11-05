namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation
{
    public class ProductionModelWithOperationsDto
    {
        public int ModelMasterId { get; set; }  // Changed from ModelId
        public string ModelCode { get; set; } = null!;
        public string ModelName { get; set; } = null!;
        public string? ModelDescription { get; set; }
        public string? Category { get; set; }
        public bool IsActive { get; set; }
        public List<ModelOperationDetailItemDto> Operations { get; set; } = new();
    }
}
