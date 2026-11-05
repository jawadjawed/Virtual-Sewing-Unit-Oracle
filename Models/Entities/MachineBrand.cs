using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection.PortableExecutable;

namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    [Table("VIRTUALSEWING_MACHINEBRAND")]
    public class MachineBrand
    {
        public int BrandId { get; set; }
        public string? BrandName { get; set; }

        // Navigation
        public ICollection<Machine> Machines { get; set; } = new List<Machine>();
    }
}
