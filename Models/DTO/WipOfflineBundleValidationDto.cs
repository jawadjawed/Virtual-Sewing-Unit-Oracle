
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    public class WipOfflineBundleValidationDto
    {
        public string BundleId { get; set; } = "";
        public string RangeNo { get; set; } = "";
        public string LineId { get; set; } = "";
        public string LineName { get; set; } = "";
        public string FloorId { get; set; } = "";

        public int TotalBundles { get; set; }
        public decimal TotalPieces { get; set; }
        public decimal InlinePieces { get; set; }
        public decimal AvailablePieces { get; set; }
        public decimal OfflinePieces { get; set; }
        public decimal WipPieces { get; set; }

        public decimal BundlePieces { get; set; }
        public int BundleInducted { get; set; }
        public int BundleCompleted { get; set; }

        public int IsEligible { get; set; }
        public string Message { get; set; } = "";
        public long CmtId { get; set; }
    }
    

    public class WipOfflineRequestDto
    {
        public string BundleId { get; set; } = "";
    }
    public class WipOfflineRaw
    {
        public string LineId { get; set; } = string.Empty;
        public string LineName { get; set; } = string.Empty;
        public decimal WipOfflinePieces { get; set; }
    }
}
