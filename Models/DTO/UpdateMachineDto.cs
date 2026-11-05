// Models/DTO/Machine/UpdateMachineDto.cs
using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine
{
    public class UpdateMachineDto
    {
        [Required]
        public int MachineId { get; set; }

        [Required]
        [StringLength(50)]
        public string MachineTagno { get; set; } = null!;

        [StringLength(200)]
        public string? MachineName { get; set; }

        [StringLength(100)]
        public string? MachineModel { get; set; }

        [StringLength(100)]
        public string? MachineCategory { get; set; }

        public int? TypeId { get; set; }
        public int? BrandId { get; set; }
        public int? LineId { get; set; }
        public bool IsActive { get; set; } = true;
    }
}