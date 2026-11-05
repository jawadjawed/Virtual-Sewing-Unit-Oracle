using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation
{
    public class BulkCreateModelOperationMappingDto
    {
        [Required]
        public int ModelMasterId { get; set; }  // Changed from ModelId

        [Required]
        [MinLength(1)]
        public List<int> OperationIds { get; set; } = new();
    }
}
