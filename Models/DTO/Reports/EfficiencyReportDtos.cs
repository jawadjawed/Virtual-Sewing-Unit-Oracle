namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports
{
    public enum ReportGranularity
    {
        Daily = 0,
        Weekly = 1,
        Monthly = 2
    }

   
    public class EfficiencyReportQuery
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public ReportGranularity Granularity { get; set; } = ReportGranularity.Weekly;
        public string? Werks { get; set; }
        public string? FloorId { get; set; }

        /// <summary>Optional: restrict the report to these LINE_IDs (single line, or a user's allowed lines).</summary>
        public List<string>? LineIds { get; set; }

        /// <summary>Adds the long-format per-line / per-day rows (used by the Excel export).</summary>
        public bool IncludeDaily { get; set; }
    }

    /// <summary>Pieces vs target for one bucket: a single day, a week/month, or the whole range.</summary>
    public class PeriodFigureDto
    {
        public decimal Pieces { get; set; }
        public decimal Target { get; set; }
        public decimal Efficiency { get; set; }
        public int WorkingDays { get; set; }

        /// <summary>Model that was assigned on that day (day figures only; empty for week/month buckets).</summary>
        public string ModelName { get; set; } = "";
    }

    /// <summary>Week / month group. Key is stable (yyyyMMdd of the bucket start).</summary>
    public class PeriodHeaderDto
    {
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public string From { get; set; } = "";   // yyyy-MM-dd, clipped to the report range
        public string To { get; set; } = "";
    }

    /// <summary>One production-day column. Days[i] of every line matches Report.Days[i].</summary>
    public class DayHeaderDto
    {
        public string Date { get; set; } = "";      // yyyy-MM-dd
        public string Label { get; set; } = "";     // "05 Oct"
        public string Weekday { get; set; } = "";   // "Mon"
        public int PeriodIndex { get; set; } = -1;  // index into Report.Periods, -1 when Granularity = Daily
    }

    /// <summary>One line, or the floor total.</summary>
    public class LineEfficiencyDto
    {
        public string LineId { get; set; } = "";
        public string LineName { get; set; } = "";
        public string ModelName { get; set; } = "";
        public decimal Pieces { get; set; }
        public decimal Target { get; set; }
        public decimal Efficiency { get; set; }          // till-date efficiency for the selected range
        public int WorkingDays { get; set; }
        public decimal AvgDailyPieces { get; set; }

        /// <summary>One figure per production day (matches Report.Days).</summary>
        public List<PeriodFigureDto> Days { get; set; } = new();

        /// <summary>Week / month sub-totals (matches Report.Periods). Empty when Granularity = Daily.</summary>
        public List<PeriodFigureDto> Periods { get; set; } = new();
    }

    /// <summary>Long-format row: one line on one day (pivot friendly, used by the Excel "Detail" sheet).</summary>
    public class DailyEfficiencyRowDto
    {
        public string Date { get; set; } = "";           // yyyy-MM-dd
        public string Week { get; set; } = "";           // "W43"
        public string Month { get; set; } = "";          // "Oct 2026"
        public string LineName { get; set; } = "";
        public string ModelName { get; set; } = "";
        public decimal Pieces { get; set; }
        public decimal Target { get; set; }
        public decimal Efficiency { get; set; }
    }

    public class EfficiencyReportDto
    {
        public string From { get; set; } = "";           // yyyy-MM-dd
        public string To { get; set; } = "";
        public string Granularity { get; set; } = "";
        public string ScopeLabel { get; set; } = "Floor"; // "Floor" or "Selected lines"
        public string Filters { get; set; } = "";         // human readable (plant / floor / line)
        public int WorkingDays { get; set; }              // days the floor actually produced
        public DateTime GeneratedAt { get; set; }

        public List<DayHeaderDto> Days { get; set; } = new();
        public List<PeriodHeaderDto> Periods { get; set; } = new();
        public LineEfficiencyDto Floor { get; set; } = new();
        public List<LineEfficiencyDto> Lines { get; set; } = new();
        public List<DailyEfficiencyRowDto>? Daily { get; set; }
    }

    public class LineLookupDto
    {
        public string LineId { get; set; } = "";
        public string LineName { get; set; } = "";
    }
}
