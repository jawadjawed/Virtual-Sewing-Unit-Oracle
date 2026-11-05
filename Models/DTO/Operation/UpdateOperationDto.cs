using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
{
    public class newUpdateOperationDto
    {
        [Required]
        public int OperationId { get; set; }

        [Required]
        [StringLength(200)]
        public string OperationName { get; set; } = null!;

        [Range(0, 999.999)]
        public decimal? OperationSam { get; set; }

        [Range(0, 999.999)]
        public decimal? OperationRate { get; set; }

        public int? MachineId { get; set; }
        public string? PerformedBy { get; set; }  // ADD THIS
    }
}
