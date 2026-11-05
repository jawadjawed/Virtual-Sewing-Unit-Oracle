namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class EfficiencyResponseDto
    {
        public decimal OverallEfficiency { get; set; }
        public List<EfficiencyLineDto> Lines { get; set; } = new();
    }
}
