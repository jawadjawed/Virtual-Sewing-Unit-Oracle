using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.QC
{
    public class EditQcInputModel
    {
        [Required]
        public string BndId { get; set; } = string.Empty;

        [Required]
        public string InspId { get; set; } = string.Empty;

        public List<PieceStatusInput> Pieces { get; set; } = new();
    }

    public class PieceStatusInput
    {
        [Required]
        public string InspieceId { get; set; } = string.Empty;

        public string? Status { get; set; }   // empty = leave unchanged
    }
}