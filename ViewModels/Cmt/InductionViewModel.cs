// ViewModels/Cmt/InductionViewModel.cs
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
        public List<TrgListItem> TargetList { get; set; } = new();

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

    public class TrgListItem
    {
        public bool Check { get; set; }
        public long CmtId { get; set; }
        public long BndId { get; set; }
        public string CjcNo { get; set; }
        public string SoSize { get; set; }
        public string RngId { get; set; }
        public string RefNo { get; set; }
        public int Tpcs { get; set; }
        public string Pmatn { get; set; }
        public string Maktx { get; set; }
        public string Vbeln { get; set; }
        public string SoColId { get; set; }
        public string SoColName { get; set; }
        public string Bstkd { get; set; }
        public string IhrezE { get; set; }
        public string Name1 { get; set; }
        public string Name4 { get; set; }
        public string FloorId { get; set; }
        public string FloorName { get; set; }
        public string Werks { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }
        public decimal Obsmv { get; set; }
        public int EmpCount { get; set; }
        public decimal Shtrg { get; set; }
        public string Status { get; set; }
        public DateTime CpuDt { get; set; }
        public TimeSpan CpuTm { get; set; }
        // Offline (Close/Clock-out) date & time from SAP
        public DateTime? ClCpuDt { get; set; }
        public TimeSpan? ClCpuTm { get; set; }

        // Computed helpers
        public DateTime InlineDateTime => CpuDt.Date + CpuTm;
        public DateTime? OfflineDateTime => ClCpuDt.HasValue && ClCpuTm.HasValue
            ? ClCpuDt.Value.Date + ClCpuTm.Value
            : null;

        public TimeSpan? Duration => OfflineDateTime.HasValue
            ? OfflineDateTime.Value - InlineDateTime
            : null;

        public string CpuDtFormatted => CpuDt.ToString("dd.MM.yyyy");
        public string CpuTmFormatted => $"{CpuTm.Hours:D2}:{CpuTm.Minutes:D2}:{CpuTm.Seconds:D2}";

        public string StatusBadgeClass => Status switch
        {
            "O" => "bg-emerald-100 text-emerald-800 border-emerald-200",
            "X" => "bg-rose-100 text-rose-800 border-rose-200",
            "C" => "bg-blue-100 text-blue-800 border-blue-200",
            _ => "bg-slate-100 text-slate-800 border-slate-200"
        };

        public string StatusText => Status switch
        {
            "O" => "Open",
            "X" => "Deleted",
            "C" => "Completed",
            _ => Status
        };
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
        public TrgListItem NewItem { get; set; }
    }
}