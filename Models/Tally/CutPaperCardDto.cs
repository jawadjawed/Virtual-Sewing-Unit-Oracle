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
    }

    public class BundleTallyDto
    {
        public string BndId { get; set; }
        public string? CjcNo { get; set; }
        public string? SoSize { get; set; }
        public int Pieces { get; set; }
        public bool IsScanned { get; set; }
        public string? ScannedStatus { get; set; }

        // Inline (induction) date & time – CPUDT + CPUTM
        public DateTime? InlineDate { get; set; }
        public TimeSpan? InlineTime { get; set; }

        // Offline (completion) date & time – CLCPUDT + CLCPUTM
        public DateTime? OfflineDate { get; set; }
        public TimeSpan? OfflineTime { get; set; }
        // 🆕 QC inspection (nullable)
        public string InspId { get; set; }
        public DateTime? QcDate { get; set; }
        public string RngId { get; set; }
    }
}