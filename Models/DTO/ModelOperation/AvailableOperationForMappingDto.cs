// Models/DTO/ModelOperation/AvailableOperationForMappingDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation
{
    public class AvailableOperationForMappingDto
    {
        public int OperationId { get; set; }
        public string OperationName { get; set; } = null!;
        public decimal? OperationSam { get; set; }
        public decimal? OperationRate { get; set; }
        public string? MachineBrand { get; set; }
        public string? MachineTagNo { get; set; }
    }
}