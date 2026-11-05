using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    public class MachineValidationResult
    {
        public bool IsValid { get; set; }
        public bool Exists { get; set; }
        public string ErrorMessage { get; set; }
        public MachineDto ExistingMachine { get; set; }
    }
}
