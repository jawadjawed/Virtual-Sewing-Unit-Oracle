namespace Virtual_Sweing_Unit_Web_Based.Models.Tally
{
    // NOTE: if SizeAvailabilityDto or ScanRow already exist elsewhere in your project,
    // delete the duplicates from this file and keep AssignRequest (that was the missing one).
    //
    // CutPaperCardDto needs these two extra properties (add them to your existing class):
    //     public List<string> Sizes { get; set; } = new();
    //     public bool IsWholePaper { get; set; }

    public class SizeAvailabilityDto
    {
        public string Size { get; set; } = "";
        public int TotalBundles { get; set; }
        public int TotalPieces { get; set; }
        public int ScannedBundles { get; set; }
        public string? AssignedLineId { get; set; }
        public string? AssignedLineName { get; set; }

        // Locked wins over Assigned: once anything is scanned inline the size is frozen.
        public string Status => ScannedBundles > 0 ? "Locked"
                              : AssignedLineId != null ? "Assigned" : "Free";
    }

    
    // Sizes == null means "all sizes" (Detail page without a line).
    public record ScanRow(string RngId, string? LineId, string? LineName,
                          DateTime ScanDate, List<string>? Sizes);

    public class AssignRequest
    {
        public string RngId { get; set; } = "";
        public string LineId { get; set; } = "";
        public List<string> Sizes { get; set; } = new();
        public bool WholePaper { get; set; }
    }
}