using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class AssignModelToLineDto
    {

        [Required]
        public int ModelMasterId { get; set; }

        [Required]
        public int LineId { get; set; }
    }
}

