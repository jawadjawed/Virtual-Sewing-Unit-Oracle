using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;

namespace Virtual_Sweing_Unit_Web_Based.Models.Exceptions
{

    public class MachineInUseException : InvalidOperationException
    {
        public IReadOnlyList<MachineUsageDto> Usages { get; }

        public MachineInUseException(string message, IEnumerable<MachineUsageDto> usages)
            : base(message)
        {
            Usages = usages.ToList();
        }
    }
}

