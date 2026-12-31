using Virtual_Sweing_Unit_Web_Based.Data.Sap;

namespace Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt
{
    // ViewModels/Cmt/InductionHistoryViewModel.cs
    public class InductionHistoryViewModel
    {
        public List<ScannedBundleItem> Inductions { get; set; } = new();

        // Filter properties
        public string? SelectedWerks { get; set; }
        public string? SelectedFloorId { get; set; }
        public string? SelectedLineId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? SearchTerm { get; set; }
        public string? DateFilterType { get; set; } = "Inline";
        public string? StatusFilter { get; set; }

        // Dropdown data
        public List<FloorListItem> AvailableFloors { get; set; } = new();
        public List<LineListItem> AvailableLines { get; set; } = new();
        public List<string> AvailablePlants { get; set; } = new();

        // Summary stats (Pcs is decimal in ScannedBundleItem; target/average target no longer exists)
        public int TotalBundles => Inductions.Count;
        public decimal TotalPieces => Inductions.Sum(x => x.Pcs);

        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
        public string? StyleFilter { get; set; }
        public string? PoFilter { get; set; }
    }
}
