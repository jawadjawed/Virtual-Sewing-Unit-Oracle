using System.Globalization;
using System.Text.RegularExpressions;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;
using Virtual_Sweing_Unit_Web_Based.Repositories;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    /// <summary>
    /// Efficiency over a date range, always at day level.
    ///
    /// Rules (kept deliberately identical to the live Hourly Efficiency screen):
    ///   pieces      = SUM(TPCS - REJPCS) of bundles offlined on that CLCPUDT
    ///   day target  = daily target of the model assigned to the line ON THAT DAY
    ///   efficiency  = pieces / target * 100, rounded to 1 decimal
    ///
    /// Every line gets one figure per production day. Weeks / months are only group sub-totals on top
    /// of those days, computed as sum(pieces) / sum(target) - never an average of daily percentages.
    ///
    /// A day counts as a WORKING day only when the floor (plant/floor scope, all lines) offlined at
    /// least one piece. That keeps Sundays and holidays out of the report, while a line that sat idle
    /// on a real production day still earns 0% for it.
    /// </summary>
    public class EfficiencyReportService : IEfficiencyReportService
    {
        private const int MaxRangeDays = 366;

        private readonly IEfficiencyReportRepository _repo;
        private readonly ILogger<EfficiencyReportService> _logger;

        public EfficiencyReportService(IEfficiencyReportRepository repo, ILogger<EfficiencyReportService> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        public async Task<List<LineLookupDto>> GetLinesAsync(string? werks, string? floorId)
        {
            var lines = await _repo.GetLinesAsync(werks, floorId);
            return lines
                .Select(l => new LineLookupDto { LineId = l.LineId.Trim(), LineName = (l.LineName ?? "").Trim() })
                .OrderBy(l => l.LineName, NaturalComparer.Instance)
                .ToList();
        }

        public async Task<EfficiencyReportDto> GetReportAsync(EfficiencyReportQuery q)
        {
            var from = q.From.Date;
            var to = q.To.Date;
            var ci = CultureInfo.InvariantCulture;

            if (to < from)
                throw new ArgumentException("To date must be on or after From date.");
            if ((to - from).TotalDays + 1 > MaxRangeDays)
                throw new ArgumentException($"Date range cannot exceed {MaxRangeDays} days.");

            // ---- scope ----------------------------------------------------------------
            var scopeLines = await _repo.GetLinesAsync(q.Werks, q.FloorId);

            var wanted = q.LineIds?
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var selected = scopeLines
                .Select(l => new SelectedLine(l.LineId.Trim(), (l.LineName ?? "").Trim()))
                .Where(l => wanted == null || wanted.Contains(l.Id))
                .OrderBy(l => l.Name, NaturalComparer.Instance)
                .ThenBy(l => l.Id, StringComparer.Ordinal)
                .ToList();

            var fromKey = Key(from);
            var toKey = Key(to);

            // ---- raw data (whole plant/floor scope, so working days are floor-wide) -----
            var pieceRows = await _repo.GetDailyPiecesAsync(fromKey, toKey, q.Werks, q.FloorId);
            var assignmentRows = await _repo.GetAssignmentHistoryAsync(
                long.Parse(fromKey), long.Parse(toKey), selected.Select(s => s.Id).ToList());

            var piecesByLineDay = new Dictionary<(string Line, DateTime Day), decimal>();
            var floorPiecesByDay = new Dictionary<DateTime, decimal>();

            foreach (var r in pieceRows)
            {
                if (!TryParseKey(r.WorkDate, out var day)) continue;
                var lineId = r.LineId.Trim();

                piecesByLineDay[(lineId, day)] =
                    piecesByLineDay.GetValueOrDefault((lineId, day)) + r.Pieces;
                floorPiecesByDay[day] = floorPiecesByDay.GetValueOrDefault(day) + r.Pieces;
            }

            // Working days = days the floor really produced. These are the day columns of the report.
            var workingDays = floorPiecesByDay
                .Where(kv => kv.Value > 0)
                .Select(kv => kv.Key)
                .OrderBy(d => d)
                .ToList();

            var assignmentsByLine = assignmentRows
                .GroupBy(a => a.LineId.Trim())
                .ToDictionary(g => g.Key, g => g.Select(ToAssignment).ToList());

            // ---- groups: none for Daily, Mon-Sun weeks, or calendar months --------------------
            var periods = q.Granularity == ReportGranularity.Daily
                ? new List<PeriodDef>()
                : BuildPeriods(from, to, q.Granularity);

            var periodIndex = periods
                .Select((p, i) => (p.Key, i))
                .ToDictionary(x => x.Key, x => x.i);

            int PeriodOf(DateTime d) => periods.Count == 0 ? -1 : periodIndex[BucketKey(d, q.Granularity)];

            var report = new EfficiencyReportDto
            {
                From = from.ToString("yyyy-MM-dd", ci),
                To = to.ToString("yyyy-MM-dd", ci),
                Granularity = q.Granularity.ToString(),
                ScopeLabel = wanted == null ? "Floor" : "Selected lines",
                Filters = BuildFilterText(q, selected),
                WorkingDays = workingDays.Count,
                GeneratedAt = DateTime.Now,
                Periods = periods.Select(p => new PeriodHeaderDto
                {
                    Key = p.Key,
                    Label = p.Label,
                    From = p.From.ToString("yyyy-MM-dd", ci),
                    To = p.To.ToString("yyyy-MM-dd", ci)
                }).ToList(),
                Days = workingDays.Select(d => new DayHeaderDto
                {
                    Date = d.ToString("yyyy-MM-dd", ci),
                    Label = d.ToString("dd MMM", ci),
                    Weekday = d.ToString("ddd", ci),
                    PeriodIndex = PeriodOf(d)
                }).ToList(),
                Daily = q.IncludeDaily ? new List<DailyEfficiencyRowDto>() : null
            };

            var floor = NewLine("", report.ScopeLabel, workingDays.Count, periods.Count);

            // ---- per line, per day ---------------------------------------------------------
            foreach (var line in selected)
            {
                assignmentsByLine.TryGetValue(line.Id, out var assigns);

                var dto = NewLine(line.Id, line.Name, workingDays.Count, periods.Count);
                string lastModel = "";

                for (int i = 0; i < workingDays.Count; i++)
                {
                    var day = workingDays[i];
                    var assignment = assigns == null ? null : Resolve(assigns, day);
                    var target = assignment?.Target ?? 0m;
                    var pieces = piecesByLineDay.GetValueOrDefault((line.Id, day));

                    // Neither a model nor any output that day: leave the cell empty.
                    if (target <= 0 && pieces <= 0) continue;

                    var hasTarget = target > 0;
                    var model = string.IsNullOrWhiteSpace(assignment?.ModelName) ? "No Model" : assignment!.ModelName;
                    if (hasTarget || !string.IsNullOrWhiteSpace(assignment?.ModelName)) lastModel = model;

                    AddFigure(dto.Days[i], pieces, target, hasTarget);
                    dto.Days[i].ModelName = model;
                    AddTotals(dto, pieces, target, hasTarget);

                    AddFigure(floor.Days[i], pieces, target, hasTarget);
                    AddTotals(floor, pieces, target, hasTarget);

                    var p = PeriodOf(day);
                    if (p >= 0)
                    {
                        AddFigure(dto.Periods[p], pieces, target, hasTarget);
                        AddFigure(floor.Periods[p], pieces, target, hasTarget);
                    }

                    report.Daily?.Add(new DailyEfficiencyRowDto
                    {
                        Date = day.ToString("yyyy-MM-dd", ci),
                        Week = $"W{ISOWeek.GetWeekOfYear(day):00}",
                        Month = day.ToString("MMM yyyy", ci),
                        LineName = line.Name,
                        ModelName = model,
                        Pieces = pieces,
                        Target = target,
                        Efficiency = Pct(pieces, target)
                    });
                }

                dto.ModelName = string.IsNullOrEmpty(lastModel) ? "No Model" : lastModel;
                Finish(dto);

                // A line with no target and no output in the whole range is just noise.
                if (dto.Pieces <= 0 && dto.Target <= 0) continue;
                report.Lines.Add(dto);
            }

            // Floor: a day / bucket counts once, not once per line.
            for (int i = 0; i < floor.Days.Count; i++) floor.Days[i].WorkingDays = 1;
            foreach (var dayHeader in report.Days.Where(x => x.PeriodIndex >= 0))
                floor.Periods[dayHeader.PeriodIndex].WorkingDays++;

            floor.WorkingDays = workingDays.Count;
            Finish(floor);
            report.Floor = floor;

            report.Daily = report.Daily?
                .OrderBy(d => d.Date, StringComparer.Ordinal)
                .ThenBy(d => d.LineName, NaturalComparer.Instance)
                .ToList();

            return report;
        }

        // =====================================================================================
        // Helpers
        // =====================================================================================

        private sealed record SelectedLine(string Id, string Name);

        private sealed class Assignment
        {
            public DateTime Start { get; init; }
            public DateTime? End { get; init; }
            public int Seq { get; init; }
            public string ModelName { get; init; } = "";
            public decimal Target { get; init; }
        }

        private sealed record PeriodDef(string Key, string Label, DateTime From, DateTime To);

        private static Assignment ToAssignment(AssignmentHistoryRaw r)
        {
            TryParseKey(r.StartDate.ToString(CultureInfo.InvariantCulture), out var start);
            DateTime? end = null;
            if (r.EndDate > 0 && TryParseKey(r.EndDate.ToString(CultureInfo.InvariantCulture), out var e))
                end = e;

            return new Assignment
            {
                Start = start,
                End = end,
                Seq = int.TryParse(r.AssignmentId?.Trim(), out var s) ? s : 0,
                ModelName = r.ModelName?.Trim() ?? "",
                Target = r.Target
            };
        }

        /// <summary>
        /// Assignment valid on a day. When a model is changed mid-day the old one ends and the
        /// new one starts the same date; the most recent start wins, so the new model's target is used.
        /// </summary>
        private static Assignment? Resolve(List<Assignment> assignments, DateTime day) =>
            assignments
                .Where(a => a.Start <= day && (a.End == null || a.End >= day))
                .OrderByDescending(a => a.Start)
                .ThenByDescending(a => a.Seq)
                .FirstOrDefault();

        private static LineEfficiencyDto NewLine(string id, string name, int dayCount, int periodCount) =>
            new()
            {
                LineId = id,
                LineName = name,
                Days = Enumerable.Range(0, dayCount).Select(_ => new PeriodFigureDto()).ToList(),
                Periods = Enumerable.Range(0, periodCount).Select(_ => new PeriodFigureDto()).ToList()
            };

        private static void AddFigure(PeriodFigureDto f, decimal pieces, decimal target, bool hasTarget)
        {
            f.Pieces += pieces;
            f.Target += target;
            if (hasTarget) f.WorkingDays++;
        }

        private static void AddTotals(LineEfficiencyDto line, decimal pieces, decimal target, bool hasTarget)
        {
            line.Pieces += pieces;
            line.Target += target;
            if (hasTarget) line.WorkingDays++;
        }

        private static void Finish(LineEfficiencyDto line)
        {
            line.Efficiency = Pct(line.Pieces, line.Target);
            line.AvgDailyPieces = line.WorkingDays > 0 ? Math.Round(line.Pieces / line.WorkingDays, 0) : 0;
            foreach (var p in line.Days) p.Efficiency = Pct(p.Pieces, p.Target);
            foreach (var p in line.Periods) p.Efficiency = Pct(p.Pieces, p.Target);
        }

        private static decimal Pct(decimal pieces, decimal target) =>
            target > 0 ? Math.Round(pieces / target * 100m, 1) : 0m;

        private static string Key(DateTime d) => d.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

        private static bool TryParseKey(string? s, out DateTime d) =>
            DateTime.TryParseExact(s?.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);

        private static DateTime StartOfWeek(DateTime d) =>
            d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));              

        private static string BucketKey(DateTime d, ReportGranularity g) => g switch
        {
            ReportGranularity.Weekly => Key(StartOfWeek(d)),
            ReportGranularity.Monthly => Key(new DateTime(d.Year, d.Month, 1)),
            _ => Key(d)
        };

        private static List<PeriodDef> BuildPeriods(DateTime from, DateTime to, ReportGranularity g)
        {
            var list = new List<PeriodDef>();
            var ci = CultureInfo.InvariantCulture;

            if (g == ReportGranularity.Weekly)
            {
                for (var s = StartOfWeek(from); s <= to; s = s.AddDays(7))
                {
                    var f = s < from ? from : s;
                    var t = s.AddDays(6) > to ? to : s.AddDays(6);
                    var label = $"Week {ISOWeek.GetWeekOfYear(s):00}  ({f.ToString("dd MMM", ci)} - {t.ToString("dd MMM", ci)})";
                    list.Add(new PeriodDef(Key(s), label, f, t));
                }
            }
            else
            {
                for (var s = new DateTime(from.Year, from.Month, 1); s <= to; s = s.AddMonths(1))
                {
                    var end = s.AddMonths(1).AddDays(-1);
                    var f = s < from ? from : s;
                    var t = end > to ? to : end;
                    list.Add(new PeriodDef(Key(s), s.ToString("MMMM yyyy", ci), f, t));
                }
            }
            return list;
        }

        private static string BuildFilterText(EfficiencyReportQuery q, List<SelectedLine> selected)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(q.Werks)) parts.Add($"Plant {q.Werks}");
            if (!string.IsNullOrWhiteSpace(q.FloorId)) parts.Add($"Floor {q.FloorId}");
            if (q.LineIds is { Count: > 0 })
                parts.Add(selected.Count == 1 ? selected[0].Name : $"{selected.Count} lines");
            return parts.Count == 0 ? "All plants / floors / lines" : string.Join(" | ", parts);
        }

        private sealed class NaturalComparer : IComparer<string?>
        {
            public static readonly NaturalComparer Instance = new();
            private static readonly Regex Chunks = new(@"\d+|\D+", RegexOptions.Compiled);

            public int Compare(string? x, string? y)
            {
                if (ReferenceEquals(x, y)) return 0;
                if (x is null) return -1;
                if (y is null) return 1;

                var a = Chunks.Matches(x);
                var b = Chunks.Matches(y);
                for (int i = 0; i < Math.Min(a.Count, b.Count); i++)
                {
                    string p = a[i].Value, q = b[i].Value;
                    int r;
                    if (char.IsDigit(p[0]) && char.IsDigit(q[0]))
                    {
                        p = p.TrimStart('0'); q = q.TrimStart('0');
                        r = p.Length != q.Length ? p.Length.CompareTo(q.Length) : string.CompareOrdinal(p, q);
                    }
                    else
                    {
                        r = string.Compare(p, q, StringComparison.OrdinalIgnoreCase);
                    }
                    if (r != 0) return r;
                }
                return a.Count.CompareTo(b.Count);
            }
        }
    }
}
