using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class ChangeLineModelDto
    {
        [Required]
        public int LineId { get; set; }

        [Required]
        public int NewModelMasterId { get; set; }
    }
}
