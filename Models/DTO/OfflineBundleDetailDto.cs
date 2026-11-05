namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    public class OfflineBundleDetailDto
    {
        public string BundleId { get; set; } = "";
        public string RangeNo { get; set; } = "";
        public string JobCard { get; set; } = "";
        public string WorkOrder { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public string PoNo { get; set; } = "";
        public string Style { get; set; } = "";
        public string FabricColor { get; set; } = "";
        public string Size { get; set; } = "";
        public int Pieces { get; set; }
        public DateTime? InductionInline { get; set; }
        public DateTime? InductionOffline { get; set; }
    }

    public class OfflineBundleDetailsResponseDto
    {
        public string LineName { get; set; } = "";
        public int TotalBundles { get; set; }
        public int TotalPieces { get; set; }
        public List<OfflineBundleDetailDto> Bundles { get; set; } = new();
    }
}
