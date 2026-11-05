namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.QC
{
    public class ViewQcViewModel
    {
        public BarcodeDetailsDto Bundle { get; set; }
        public string InspectionId { get; set; }
        public List<PieceDto> Pieces { get; set; }
    }
}
