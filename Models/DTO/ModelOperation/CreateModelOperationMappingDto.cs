using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation
{
    public class CreateModelOperationMappingDto

    {
        [Required]
        public int ModelMasterId { get; set; }  // Changed from ModelId

        [Required]
        public int OperationId { get; set; }

        public int SequenceOrder { get; set; }
    }
}
