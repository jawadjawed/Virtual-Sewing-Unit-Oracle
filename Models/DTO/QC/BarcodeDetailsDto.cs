namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.QC
{
    public class BarcodeDetailsDto
    {
        public string BndId { get; set; }
        public int Tpcs { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }

        public string RngId { get; set; }           // Cutting range ID
        public string CjcNo { get; set; }           // Job card number
        public string Customer { get; set; }
        public string StyleCode { get; set; }
        public string StyleDesc { get; set; }
        public string Color { get; set; }
        public string Size { get; set; }
        public string? InspId { get; set; }
        public int InspectedPcs { get; set; }
        public int DefectivePcs { get; set; }
        public int RejectedPcs { get; set; }

    }
    public class CompleteInspectionRequest
    {
        public string InspId { get; set; } = "";
        public List<FaultAssignRequest> Faults { get; set; } = [];
        public List<string> RejectedPieceIds { get; set; } = [];
        public string? Remarks { get; set; }
    }
}
