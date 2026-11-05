using System.Data;
using System.Globalization;
using FastReport;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;
using FastReport.Export.PdfSimple;

namespace Virtual_Sweing_Unit_Web_Based.Services.Export
{
    public interface IEfficiencyPdfExporter
    {
        byte[] Build(EfficiencyReportDto report);
    }

    public class EfficiencyPdfExporter : IEfficiencyPdfExporter
    {
        private readonly string _templatePath;

        public EfficiencyPdfExporter(IWebHostEnvironment env)
        {
            _templatePath = Path.Combine(env.ContentRootPath, "Reports", "EfficiencyReport.frx");
        }

        private static DataTable BuildPdfRows(EfficiencyReportDto report)
        {
            var table = new DataTable("Rows");

            table.Columns.Add("RowType", typeof(int));
            table.Columns.Add("Line", typeof(string));
            table.Columns.Add("Model", typeof(string));
            table.Columns.Add("Period", typeof(string));
            table.Columns.Add("Days", typeof(int));
            table.Columns.Add("Pieces", typeof(decimal));
            table.Columns.Add("Target", typeof(decimal));
            table.Columns.Add("Eff", typeof(decimal));
            table.Columns.Add("EffText", typeof(string));

            void AddRow(
                int rowType,
                string? line,
                string? model,
                string? period,
                int days,
                decimal pieces,
                decimal target,
                decimal efficiency)
            {
                table.Rows.Add(
                    rowType,
                    line ?? string.Empty,
                    model ?? string.Empty,
                    period ?? string.Empty,
                    days,
                    pieces,
                    target,
                    efficiency,
                    efficiency.ToString("0.0", CultureInfo.InvariantCulture) + "%"
                );
            }

            // 1. Overall floor total.
            AddRow(
                0,
                $"{report.Floor.LineName} (total)",
                string.Empty,
                "Selected range total",
                Convert.ToInt32(report.Floor.WorkingDays),
                report.Floor.Pieces,
                report.Floor.Target,
                report.Floor.Efficiency
            );

            // 2. Each line, followed by its daily rows and period subtotals.
            foreach (var line in report.Lines)
            {
                AddRow(
                    0,
                    line.LineName,
                    line.ModelName,
                    "Line total",
                    Convert.ToInt32(line.WorkingDays),
                    line.Pieces,
                    line.Target,
                    line.Efficiency
                );

                // The day metadata and line-day metrics use matching indexes,
                // as they do in your existing Excel exporter.
                int dayCount = Math.Min(report.Days.Count, line.Days.Count);

                for (int i = 0; i < dayCount; i++)
                {
                    var day = report.Days[i];
                    var metric = line.Days[i];

                    AddRow(
                        1,
                        line.LineName,
                        metric.ModelName,
                        $"{day.Weekday} {day.Label}",
                        metric.Pieces > 0 || metric.Target > 0 ? 1 : 0,
                        metric.Pieces,
                        metric.Target,
                        metric.Efficiency
                    );

                    // Daily granularity has no period subtotal.
                    int periodIndex = day.PeriodIndex;

                    bool isLastDayOfPeriod =
                        periodIndex >= 0 &&
                        (i == dayCount - 1 ||
                         report.Days[i + 1].PeriodIndex != periodIndex);

                    if (!isLastDayOfPeriod)
                        continue;

                    if (periodIndex >= report.Periods.Count ||
                        periodIndex >= line.Periods.Count)
                    {
                        continue;
                    }

                    var subtotal = line.Periods[periodIndex];

                    int periodWorkingDays = 0;

                    for (int j = 0; j < dayCount; j++)
                    {
                        if (report.Days[j].PeriodIndex == periodIndex &&
                            (line.Days[j].Pieces > 0 ||
                             line.Days[j].Target > 0))
                        {
                            periodWorkingDays++;
                        }
                    }

                    AddRow(
                        2,
                        line.LineName,
                        string.Empty,
                        $"{report.Periods[periodIndex].Label} total",
                        periodWorkingDays,
                        subtotal.Pieces,
                        subtotal.Target,
                        subtotal.Efficiency
                    );
                }
            }

            return table;
        }

        public byte[] Build(EfficiencyReportDto r)
        {
            if (!File.Exists(_templatePath))
                throw new FileNotFoundException("FastReport template not found.", _templatePath);

            using var report = new Report();
            report.Load(_templatePath);
            var rows = BuildPdfRows(r); 

            report.RegisterData(rows, "Rows");

            var rowsSource = report.GetDataSource("Rows")
                ?? throw new InvalidOperationException(
                    "FastReport data source 'Rows' could not be registered.");

            rowsSource.Enabled = true;

            if (report.FindObject("Data1") is not DataBand dataBand)
            {
                throw new InvalidOperationException(
                    "FastReport DataBand 'Data1' was not found in the template.");
            }

            // Explicitly connect the band's source to the complete table.
            dataBand.DataSource = rowsSource;

            // Continue with your existing parameter assignment,
            // report.Prepare(), and PDF export logic.
            var ds = new DataSet();
            ds.Tables.Add(BuildRows(r));
            report.RegisterData(ds);
            report.GetDataSource("Rows").Enabled = true;

            report.SetParameterValue("ReportTitle", "Line Efficiency Report");
            report.SetParameterValue("DateRange", $"{Fmt(r.From)}  to  {Fmt(r.To)}");
            report.SetParameterValue("ViewBy", r.Granularity);
            report.SetParameterValue("Scope", r.Filters);
            report.SetParameterValue("WorkingDays", r.WorkingDays.ToString());
            report.SetParameterValue("FloorLabel", r.ScopeLabel + " efficiency");
            report.SetParameterValue("FloorEfficiency", r.Floor.Efficiency.ToString("0.0") + "%");
            report.SetParameterValue("FloorPieces", r.Floor.Pieces.ToString("#,##0"));
            report.SetParameterValue("FloorTarget", r.Floor.Target.ToString("#,##0"));
            report.SetParameterValue("GeneratedOn", r.GeneratedAt.ToString("dd-MMM-yyyy HH:mm"));

            report.Prepare();

            using var pdf = new PDFSimpleExport();
            using var ms = new MemoryStream();
            report.Export(pdf, ms);
            return ms.ToArray();
        }

        private static DataTable BuildRows(EfficiencyReportDto r)
        {
            var t = new DataTable("Rows");
            t.Columns.Add("RowType", typeof(int));        // 0 = line header, 1 = day, 2 = week/month sub-total
            t.Columns.Add("Line", typeof(string));
            t.Columns.Add("Model", typeof(string));
            t.Columns.Add("Period", typeof(string));
            t.Columns.Add("Days", typeof(string));
            t.Columns.Add("Pieces", typeof(string));
            t.Columns.Add("Target", typeof(string));
            t.Columns.Add("Eff", typeof(decimal));         // numeric: drives the colour rules
            t.Columns.Add("EffText", typeof(string));

            AddBlock(t, r.Floor, r, isFloor: true);
            foreach (var l in r.Lines) AddBlock(t, l, r, isFloor: false);
            return t;
        }

        private static void AddBlock(DataTable t, LineEfficiencyDto l, EfficiencyReportDto r, bool isFloor)
        {
            // ---- line header: till-date figures
            t.Rows.Add(0,
                isFloor ? $"{l.LineName} (total)" : l.LineName,
                isFloor ? "" : l.ModelName,
                $"Till-date  ({Fmt(r.From)} - {Fmt(r.To)})",
                l.WorkingDays.ToString(), Num(l.Pieces), Num(l.Target),
                l.Efficiency, Pct(l.Efficiency));

            // Last day index of every week / month, so the sub-total row lands right after it.
            var lastDayOfPeriod = new Dictionary<int, int>();
            for (int i = 0; i < r.Days.Count; i++)
                if (r.Days[i].PeriodIndex >= 0) lastDayOfPeriod[r.Days[i].PeriodIndex] = i;

            // ---- every production day, with sub-totals
            for (int i = 0; i < r.Days.Count; i++)
            {
                var d = r.Days[i];
                var f = l.Days[i];

                if (f.Pieces > 0 || f.Target > 0)
                {
                    t.Rows.Add(1, "", isFloor ? "" : f.ModelName,
                        $"      {d.Weekday}  {DayLabel(d.Date)}",
                        f.WorkingDays > 0 ? "1" : "", Num(f.Pieces), Num(f.Target),
                        f.Efficiency, Pct(f.Efficiency));
                }

                if (d.PeriodIndex >= 0 && lastDayOfPeriod[d.PeriodIndex] == i)
                {
                    var p = l.Periods[d.PeriodIndex];
                    if (p.Pieces > 0 || p.Target > 0)
                    {
                        t.Rows.Add(2, "", "",
                            $"   {r.Periods[d.PeriodIndex].Label}  -  total",
                            p.WorkingDays.ToString(), Num(p.Pieces), Num(p.Target),
                            p.Efficiency, Pct(p.Efficiency));
                    }
                }
            }
        }

        private static string Num(decimal v) => v.ToString("#,##0", CultureInfo.InvariantCulture);
        private static string Pct(decimal v) => v.ToString("0.0", CultureInfo.InvariantCulture) + "%";

        private static string Fmt(string iso) =>
            DateTime.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd-MMM-yyyy");

        private static string DayLabel(string iso) =>
            DateTime.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd-MMM-yyyy");
    }
}
