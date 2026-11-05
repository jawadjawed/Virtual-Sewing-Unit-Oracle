using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.Dtos
{
    public class UpdateLineDto
    {
        [Required]
        public int LineId { get; set; }

        [Required, StringLength(100)]
        public string LineName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Werks { get; set; }

        [StringLength(20)]
        public string? FloorId { get; set; }
    }
}