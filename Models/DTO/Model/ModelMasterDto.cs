namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class ModelMasterDto
    {
        public int ModelMasterId { get; set; }  
        public string ModelCode { get; set; } = null!;
        public string ModelName { get; set; } = null!;
        public string? ModelDescription { get; set; }
        public string? Category { get; set; }
        public string? Target { get; set; }
        public bool IsActive { get; set; }
        public int UsageCount { get; set; }
        public List<string> AssignedLineNames { get; set; } = new();
    }
}