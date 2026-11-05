using System.Reflection.PortableExecutable;

namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class MachineType
    {
        public int TypeId { get; set; }
        public string? TypeName { get; set; }

        // Navigation
        public ICollection<Machine> Machines { get; set; } = new List<Machine>();
    }
}
