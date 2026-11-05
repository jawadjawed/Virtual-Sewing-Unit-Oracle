//using System.ComponentModel.DataAnnotations.Schema;

//namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
//{
//    public class Machine
//    {
//        public int MachineId { get; set; }
//        public string? MachineName { get; set; }
//        public int? TypeId { get; set; }
//        public int? BrandId { get; set; }
//        [Column("MACHINE_CATEGORY")]
//        public string? MachineCategory { get; set; }
//        public string? MachineModel { get; set; }
//        public string? MachineTagno { get; set; }

//        // Navigation
//        public MachineType? Type { get; set; }
//        public MachineBrand? Brand { get; set; }
//        public int? CurrentLineId { get; set; }

//        // Line navigation - UPDATED to use VirtualSewingLine
//        public virtual VirtualSewingLine CurrentLine { get; set; }
//    }



//}


// Models/Entities/Machine.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class Machine
    {
        public int MachineId { get; set; }
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineTagno { get; set; }
        public string? MachineCategory { get; set; }
        public int? TypeId { get; set; }
        public int? BrandId { get; set; }
        public int? CurrentLineId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; }

        // Navigation properties
        public MachineType? Type { get; set; }
        public MachineBrand? Brand { get; set; }
        public Line? CurrentLine { get; set; }
    }
}