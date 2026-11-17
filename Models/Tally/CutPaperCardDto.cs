namespace Virtual_Sweing_Unit_Web_Based.Models.Tally
{
    public class CutPaperCardDto
    {
        public string RngId { get; set; }
        public string? RefNo { get; set; }           // from ZPP_CJCRANGES
        public int TotalBundles { get; set; }
        public int ScannedBundles { get; set; }
        public int RemainingBundles { get; set; }
        public int TotalPieces { get; set; }
        public int ScannedPieces { get; set; }
        public int RemainingPieces { get; set; }
        public string? LineId { get; set; }
        public string? LineName { get; set; }
        public DateTime? ScanDate { get; set; }
        public List<BundleTallyDto> Bundles { get; set; } = new();
        public List<string> Sizes { get; set; } = new();
        public bool IsWholePaper { get; set; }
        public List<string> Styles { get; set; } = new();
        public List<string> PoNumbers { get; set; } = new();
        public List<string> Colors { get; set; } = new();
        public List<string> WorkOrders { get; set; } = new();
        public List<string> Customers { get; set; } = new();
        public List<string> JobCards { get; set; } = new();
  
    public List<CutPaperBreakdownDto> Breakdown { get; set; } = new();
    }
    public class BundleTallyDto
    {
        public string BndId { get; set; }
        public string? CjcNo { get; set; }
        public string? SoSize { get; set; }
        public int Pieces { get; set; }
        public bool IsScanned { get; set; }
        public string? ScannedStatus { get; set; }

       
        public DateTime? InlineDate { get; set; }
        public TimeSpan? InlineTime { get; set; }

       
        public DateTime? OfflineDate { get; set; }
        public TimeSpan? OfflineTime { get; set; }
      
        public string InspId { get; set; }
        public DateTime? QcDate { get; set; }
        public string RngId { get; set; }
        
        public string? WorkOrder { get; set; }
        public string? CustomerName { get; set; }
        public string? PoNo { get; set; }
        public string? Style { get; set; }
        public string? FabricColor { get; set; }

    }
    public class CutPaperBreakdownDto
    {
        public string? Customer { get; set; }
        public string? WorkOrder { get; set; }
        public string? PoNo { get; set; }
        public string? Style { get; set; }
        public string? Color { get; set; }
        public int TotalBundles { get; set; }
        public int ScannedBundles { get; set; }
        public int TotalPieces { get; set; }
        public int ScannedPieces { get; set; }
    }
}