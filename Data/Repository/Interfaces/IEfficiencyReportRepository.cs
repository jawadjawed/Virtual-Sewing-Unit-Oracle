namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public interface IEfficiencyReportRepository
    {
        /// <summary>All lines in the plant/floor scope (never filtered by a selected line).</summary>
        Task<List<ReportLineRaw>> GetLinesAsync(string? werks, string? floorId);

        /// <summary>Offlined pieces per line per day (CLCPUDT) for the whole plant/floor scope.</summary>
        Task<List<DailyPiecesRaw>> GetDailyPiecesAsync(string fromDate, string toDate, string? werks, string? floorId);

        /// <summary>Model assignments (with their target) that overlap the range - active AND ended.</summary>
        Task<List<AssignmentHistoryRaw>> GetAssignmentHistoryAsync(long fromDate, long toDate, IReadOnlyCollection<string> lineIds);
    }

    public class ReportLineRaw
    {
        public string LineId { get; set; } = "";
        public string LineName { get; set; } = "";
    }

    public class DailyPiecesRaw
    {
        public string LineId { get; set; } = "";
        public string WorkDate { get; set; } = "";   // yyyyMMdd
        public decimal Pieces { get; set; }
    }

    public class AssignmentHistoryRaw
    {
        public string LineId { get; set; } = "";
        public string AssignmentId { get; set; } = "";
        public long StartDate { get; set; }          // yyyyMMdd
        public long EndDate { get; set; }            // yyyyMMdd, 0 = still active
        public string ModelName { get; set; } = "";
        public decimal Target { get; set; }
    }
}
