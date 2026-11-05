using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class CreateModelMasterDto
    {
        [Required, StringLength(50)]
        public string ModelCode { get; set; } = null!;

        [Required, StringLength(200)]
        public string ModelName { get; set; } = null!;

        [StringLength(500)]
        public string? ModelDescription { get; set; }

        public string? Category { get; set; }
        public string? Target { get; set; }
    }
}
