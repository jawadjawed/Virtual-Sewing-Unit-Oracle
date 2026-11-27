using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.QC
{
    public class AddPiecesRequest
    {
        [Required]
        public string BndId { get; set; } = string.Empty;

        [Range(1, 10000, ErrorMessage = "Additional pieces must be at least 1.")]
        public int Count { get; set; }
    }

    public class AddPiecesResultDto
    {
        public string InspId { get; set; } = string.Empty;
        public int ActualPcs { get; set; }
        public List<PieceDto> Pieces { get; set; } = new();
    }
}