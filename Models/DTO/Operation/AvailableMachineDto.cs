// Models/DTO/Operation/AvailableMachineDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
{
    public class AvailableMachineDto
    {
        public int MachineId { get; set; }
        public string DisplayName { get; set; } = null!;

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
}