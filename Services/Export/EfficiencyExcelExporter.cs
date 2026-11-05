using System.Globalization;
using ClosedXML.Excel;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

namespace Virtual_Sweing_Unit_Web_Based.Services.Export
{
    public interface IEfficiencyExcelExporter
    {
        byte[] Build(EfficiencyReportDto report);
    }

    /// <summary>
    /// NuGet: ClosedXML.
    /// Sheets (in this order; the file opens on the first):
    ///   Daily Efficiency   line x day efficiency %, with a sub-total column after every week / month
    ///   Daily Pieces       same layout, pieces
    ///   Daily Target       same layout, target
    ///   Detail             long format, one row per line per day (filter / pivot friendly)
    ///   Summary            one row per line: till-date totals
    /// </summary>
    public class EfficiencyExcelExporter : IEfficiencyExcelExporter
    {
        private static readonly XLColor Header = XLColor.FromHtml("#0F766E");
        private static readonly XLColor GroupHeader = XLColor.FromHtml("#134E4A");
        private static readonly XLColor FloorFill = XLColor.FromHtml("#E2E8F0");
        private static readonly XLColor SubtotalFill = XLColor.FromHtml("#F1F5F9");
        private static readonly XLColor Good = XLColor.FromHtml("#D1FAE5");
        private static readonly XLColor Mid = XLColor.FromHtml("#FEF3C7");
        private static readonly XLColor Bad = XLColor.FromHtml("#FEE2E2");

        private const string PctFormat = "0.0\"%\"";
        private const int FirstHeaderRow = 5;

        private enum Metric { Efficiency, Pieces, Target }

        // One physical column of a matrix sheet.
        private sealed record Col(int DayIndex, int PeriodIndex, bool IsSubtotal);

        public byte[] Build(EfficiencyReportDto r)
        {
            using var wb = new XLWorkbook();

            // The day-wise sheets come first, so the file opens on the detailed view, not on a summary.
            BuildMatrix(wb.Worksheets.Add("Daily Efficiency"), r, Metric.Efficiency);
            BuildMatrix(wb.Worksheets.Add("Daily Pieces"), r, Metric.Pieces);
            BuildMatrix(wb.Worksheets.Add("Daily Target"), r, Metric.Target);
            if (r.Daily != null) BuildDetail(wb.Worksheets.Add("Detail"), r);
            BuildSummary(wb.Worksheets.Add("Summary"), r);

            wb.Worksheet("Daily Efficiency").SetTabActive();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        // ---------------------------------------------------------------- Summary
        private static void BuildSummary(IXLWorksheet ws, EfficiencyReportDto r)
        {
            Title(ws, "Line Efficiency Report - Summary", r);

            int row = FirstHeaderRow;
            string[] heads = { "Line", "Model", "Working Days", "Total Pieces", "Total Target", "Avg Daily Pcs", "Till-date Efficiency" };
            for (int c = 0; c < heads.Length; c++) HeaderCell(ws.Cell(row, c + 1), heads[c], Header);
            row++;

            SummaryRow(ws, row++, r.Floor, isFloor: true);
            foreach (var l in r.Lines) SummaryRow(ws, row++, l, isFloor: false);

            ws.SheetView.FreezeRows(FirstHeaderRow);
            ws.Columns().AdjustToContents();
            ws.Column(1).Width = Math.Max(ws.Column(1).Width, 18);
        }

        private static void SummaryRow(IXLWorksheet ws, int row, LineEfficiencyDto l, bool isFloor)
        {
            ws.Cell(row, 1).Value = isFloor ? $"{l.LineName} (total)" : l.LineName;
            ws.Cell(row, 2).Value = l.ModelName;
            ws.Cell(row, 3).Value = l.WorkingDays;
            ws.Cell(row, 4).Value = (double)l.Pieces;
            ws.Cell(row, 5).Value = (double)l.Target;
            ws.Cell(row, 6).Value = (double)l.AvgDailyPieces;
            ws.Cell(row, 7).Value = (double)l.Efficiency;

            ws.Range(row, 4, row, 6).Style.NumberFormat.Format = "#,##0";
            ws.Cell(row, 7).Style.NumberFormat.Format = PctFormat;
            ws.Range(row, 3, row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            if (isFloor)
            {
                var rng = ws.Range(row, 1, row, 7);
                rng.Style.Font.Bold = true;
                rng.Style.Fill.BackgroundColor = FloorFill;
            }
            ColorEff(ws.Cell(row, 7), l.Efficiency, l.Target);
        }

        // ---------------------------------------------------------------- Line x day matrix
        private static void BuildMatrix(IXLWorksheet ws, EfficiencyReportDto r, Metric metric)
        {
            var title = metric switch
            {
                Metric.Efficiency => "Daily efficiency %",
                Metric.Pieces => "Daily pieces",
                _ => "Daily target"
            };
            Title(ws, $"{title} - every line, every production day", r);

            var cols = BuildColumns(r);
            bool grouped = r.Periods.Count > 0;
            int headerRows = grouped ? 2 : 1;
            int dayRow = FirstHeaderRow + headerRows - 1;
            const int fixedCols = 3;                      // Line | Model | Till-date / Total

            // ---- headers
            string totalHead = metric == Metric.Efficiency ? "Till-date" : "Total";
            HeaderCell(ws.Cell(FirstHeaderRow, 1), "Line", Header);
            HeaderCell(ws.Cell(FirstHeaderRow, 2), "Model", Header);
            HeaderCell(ws.Cell(FirstHeaderRow, 3), totalHead, Header);
            if (grouped)
            {
                for (int c = 1; c <= fixedCols; c++)
                {
                    HeaderCell(ws.Cell(dayRow, c), "", Header);
                    ws.Range(FirstHeaderRow, c, dayRow, c).Merge();
                }
            }

            for (int i = 0; i < cols.Count; i++)
            {
                int xl = fixedCols + 1 + i;
                var col = cols[i];

                if (col.IsSubtotal)
                {
                    HeaderCell(ws.Cell(dayRow, xl), r.Granularity == "Monthly" ? "Month total" : "Week total", Header);
                }
                else
                {
                    var d = r.Days[col.DayIndex];
                    HeaderCell(ws.Cell(dayRow, xl), $"{d.Weekday}\n{d.Label}", Header);
                }
            }

            if (grouped)
            {
                // One merged group header per week / month, spanning its day columns + its total column.
                int start = 0;
                while (start < cols.Count)
                {
                    int p = cols[start].PeriodIndex;
                    int end = start;
                    while (end + 1 < cols.Count && cols[end + 1].PeriodIndex == p) end++;

                    var rng = ws.Range(FirstHeaderRow, fixedCols + 1 + start, FirstHeaderRow, fixedCols + 1 + end);
                    HeaderCell(rng.FirstCell(), r.Periods[p].Label, GroupHeader);
                    rng.Merge();
                    rng.Style.Fill.BackgroundColor = GroupHeader;
                    start = end + 1;
                }
            }

            // ---- rows: floor first, then every line
            int row = dayRow + 1;
            MatrixRow(ws, row++, r.Floor, cols, metric, fixedCols, isFloor: true);
            foreach (var l in r.Lines)
                MatrixRow(ws, row++, l, cols, metric, fixedCols, isFloor: false);

            ws.SheetView.FreezeRows(dayRow);
            ws.SheetView.FreezeColumns(2);
            ws.Columns().AdjustToContents();
            ws.Column(1).Width = Math.Max(ws.Column(1).Width, 14);
            ws.Column(2).Width = Math.Max(Math.Min(ws.Column(2).Width, 28), 14);
            for (int c = fixedCols + 1; c <= fixedCols + cols.Count; c++)
                ws.Column(c).Width = Math.Max(ws.Column(c).Width, 9);
            ws.Row(dayRow).Height = 30;
        }

        private static List<Col> BuildColumns(EfficiencyReportDto r)
        {
            var cols = new List<Col>();
            for (int i = 0; i < r.Days.Count; i++)
            {
                cols.Add(new Col(i, r.Days[i].PeriodIndex, false));

                bool lastOfPeriod = r.Days[i].PeriodIndex >= 0 &&
                    (i == r.Days.Count - 1 || r.Days[i + 1].PeriodIndex != r.Days[i].PeriodIndex);
                if (lastOfPeriod)
                    cols.Add(new Col(-1, r.Days[i].PeriodIndex, true));
            }
            return cols;
        }

        private static void MatrixRow(IXLWorksheet ws, int row, LineEfficiencyDto l, List<Col> cols,
            Metric metric, int fixedCols, bool isFloor)
        {
            ws.Cell(row, 1).Value = isFloor ? $"{l.LineName} (total)" : l.LineName;
            ws.Cell(row, 2).Value = isFloor ? "" : l.ModelName;

            // Till-date / total column
            WriteFigure(ws.Cell(row, 3), metric, l.Pieces, l.Target, l.Efficiency, forceValue: true);
            ws.Cell(row, 3).Style.Font.Bold = true;

            for (int i = 0; i < cols.Count; i++)
            {
                var cell = ws.Cell(row, fixedCols + 1 + i);
                var col = cols[i];
                var f = col.IsSubtotal ? l.Periods[col.PeriodIndex] : l.Days[col.DayIndex];

                if (f.Pieces <= 0 && f.Target <= 0)
                {
                    cell.Value = "-";
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cell.Style.Font.FontColor = XLColor.FromHtml("#94A3B8");
                }
                else
                {
                    WriteFigure(cell, metric, f.Pieces, f.Target, f.Efficiency, forceValue: false);
                }

                if (col.IsSubtotal)
                {
                    cell.Style.Font.Bold = true;
                    if (metric != Metric.Efficiency) cell.Style.Fill.BackgroundColor = SubtotalFill;
                }
            }

            if (isFloor)
            {
                var rng = ws.Range(row, 1, row, fixedCols + cols.Count);
                rng.Style.Font.Bold = true;
                if (metric != Metric.Efficiency)
                    rng.Style.Fill.BackgroundColor = FloorFill;
                else
                    ws.Range(row, 1, row, 2).Style.Fill.BackgroundColor = FloorFill;
            }
        }

        private static void WriteFigure(IXLCell cell, Metric metric, decimal pieces, decimal target, decimal eff, bool forceValue)
        {
            switch (metric)
            {
                case Metric.Efficiency:
                    cell.Value = (double)eff;
                    cell.Style.NumberFormat.Format = PctFormat;
                    ColorEff(cell, eff, target);
                    break;
                case Metric.Pieces:
                    cell.Value = (double)pieces;
                    cell.Style.NumberFormat.Format = "#,##0";
                    break;
                default:
                    cell.Value = (double)target;
                    cell.Style.NumberFormat.Format = "#,##0";
                    break;
            }
        }

        // ---------------------------------------------------------------- Detail (long format)
        private static void BuildDetail(IXLWorksheet ws, EfficiencyReportDto r)
        {
            Title(ws, "Detail - one row per line per day", r);

            int row = FirstHeaderRow;
            string[] heads = { "Date", "Week", "Month", "Line", "Model", "Pieces", "Target", "Efficiency" };
            for (int c = 0; c < heads.Length; c++) HeaderCell(ws.Cell(row, c + 1), heads[c], Header);
            row++;

            foreach (var d in r.Daily!)
            {
                ws.Cell(row, 1).Value = DateTime.ParseExact(d.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                ws.Cell(row, 1).Style.DateFormat.Format = "dd-MMM-yyyy";
                ws.Cell(row, 2).Value = d.Week;
                ws.Cell(row, 3).Value = d.Month;
                ws.Cell(row, 4).Value = d.LineName;
                ws.Cell(row, 5).Value = d.ModelName;
                ws.Cell(row, 6).Value = (double)d.Pieces;
                ws.Cell(row, 7).Value = (double)d.Target;
                ws.Cell(row, 8).Value = (double)d.Efficiency;
                ws.Range(row, 6, row, 7).Style.NumberFormat.Format = "#,##0";
                ws.Cell(row, 8).Style.NumberFormat.Format = PctFormat;
                ColorEff(ws.Cell(row, 8), d.Efficiency, d.Target);
                row++;
            }

            if (row > FirstHeaderRow + 1) ws.Range(FirstHeaderRow, 1, row - 1, heads.Length).SetAutoFilter();
            ws.SheetView.FreezeRows(FirstHeaderRow);
            ws.Columns().AdjustToContents();
        }

        // ---------------------------------------------------------------- shared
        private static void Title(IXLWorksheet ws, string title, EfficiencyReportDto r)
        {
            ws.Cell(1, 1).Value = title;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 16;

            ws.Cell(2, 1).Value = $"Period: {r.From} to {r.To}  |  Grouped by: {r.Granularity}  |  Production days: {r.WorkingDays}";
            ws.Cell(3, 1).Value = $"Scope: {r.Filters}  |  Generated: {r.GeneratedAt:dd-MMM-yyyy HH:mm}";
            ws.Range(2, 1, 3, 1).Style.Font.FontColor = XLColor.FromHtml("#475569");
        }

        private static void HeaderCell(IXLCell c, string text, XLColor fill)
        {
            c.Value = text;
            c.Style.Font.Bold = true;
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Fill.BackgroundColor = fill;
            c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            c.Style.Alignment.WrapText = true;
        }

        // Same thresholds as the live screen: >= 80 green, >= 50 amber, below red.
        private static void ColorEff(IXLCell c, decimal eff, decimal target)
        {
            if (target <= 0) return;
            c.Style.Fill.BackgroundColor = eff >= 80 ? Good : eff >= 50 ? Mid : Bad;
        }
    }
}
