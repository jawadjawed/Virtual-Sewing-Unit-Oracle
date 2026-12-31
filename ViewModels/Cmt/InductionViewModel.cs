// ViewModels/Cmt/InductionViewModel.cs
using Virtual_Sweing_Unit_Web_Based.Data.Sap;

namespace Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt
{
    public class InductionViewModel
    {
        public string Werks { get; set; } = "1300";
        public string FloorId { get; set; }
        public string FloorName { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }
        public string BundleId { get; set; }
        public string RangeId { get; set; }

        public List<FloorListItem> FloorList { get; set; } = new();
        public List<LineListItem> LineList { get; set; } = new();
        public List<ScannedBundleItem> TargetList { get; set; } = new();   // scanned bundles on the selected line

        // Totals for the selected floor/line
        public int TotalBundles { get; set; }
        public decimal TotalPcs { get; set; }

        public string Message { get; set; }
        public string MessageType { get; set; }
        public bool IsLocked { get; set; }
    }

    public class FloorListItem
    {
        public string Werks { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }
        public string FloorId { get; set; }
        public string FloorName { get; set; }
    }

    public class LineListItem
    {
        public string Werks { get; set; }
        public string FloorId { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }
    }

    public class BundleScanRequest
    {
        public string Werks { get; set; }
        public string FloorId { get; set; }
        public string LineId { get; set; }
        public string ScannedValue { get; set; }
        public bool IsRange { get; set; }
    }

    public class BundleScanResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string MessageType { get; set; }
        public ScannedBundleItem NewItem { get; set; }
    }
}