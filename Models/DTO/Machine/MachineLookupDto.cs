// Models/DTO/Machine/MachineLookupDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine
{
    public class MachineLookupDto
    {
        public int MachineId { get; set; }
        public string DisplayName { get; set; } = null!;

        public MachineLookupDto() { }

        public MachineLookupDto(int machineId, string? displayName)
        {
            MachineId = machineId;
            DisplayName = displayName ?? "Unknown Machine";
        }
    }
}