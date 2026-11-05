using CMT_Offline_Testing.Models.DTOs;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.QC
{
    public class EditQcViewModel
    {
        public string BndId { get; set; }
        public string InspId { get; set; }
        public int Tpcs { get; set; }         // from bundle
        public int ActualPcs { get; set; }    // from inspection
        public string LineId { get; set; }
        public BarcodeDetailsDto Bundle { get; set; }  // same as View
        public List<PieceEditDto> Pieces { get; set; }
    }
    public class PieceEditDto
    {
        public string InspieceId { get; set; }
        public int PieceNo { get; set; }
        public string Status { get; set; }   
        public List<FaultAssignmentDto> Faults { get; set; }
    }
}
