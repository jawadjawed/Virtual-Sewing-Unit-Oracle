// Models/DTO/Machine/AvailableMachineDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine
{
    public class AvailableMachineDto
    {
        public int MachineId { get; set; }
        public string MachineTagNo { get; set; } = null!;
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineCategory { get; set; }
        public string? TypeName { get; set; }
        public string? BrandName { get; set; }
        public bool IsAvailable { get; set; }
    }
}