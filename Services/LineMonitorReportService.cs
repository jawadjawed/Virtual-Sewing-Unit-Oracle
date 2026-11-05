

//using FastReport;
//using FastReport.Export.PdfSimple;
//using System.Drawing;
//using FastReport.Utils;

//using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
//using Virtual_Sweing_Unit_Web_Based.Models.Reporting;
//using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public class LineMonitorReportService : ILineMonitorReportService
//    {
//        private readonly ILogger<LineMonitorReportService> _logger;

//        // mm -> FastReport internal units
//        private const float Mm = 3.7795275590551181f;

//        // Column layout (mm), sums to ~281mm = A4 landscape printable width
//        private const float ColMachine = 40f;
//        private const float ColOperation = 60f;
//        private const float ColOperator = 40f;
//        private const float ColScanIn = 25f;
//        private const float ColScanOut = 25f;
//        private const float ColDuration = 25f;
//        private const float ColPieces = 20f;
//        private const float ColEfficiency = 25f;
//        private const float ColStatus = 21f;

//        public LineMonitorReportService(ILogger<LineMonitorReportService> logger)
//        {
//            _logger = logger;
//        }

//        public byte[] GeneratePdf(List<LineDto> lines, string filterLineName)
//        {
//            var rows = LineMonitorReportMapper.Flatten(lines);
//            var table = LineMonitorReportMapper.ToDataTable(rows);

//            using var report = new Report();
//            try
//            {
//                var page = new ReportPage { Name = "Page1", Landscape = true };
//                page.PaperWidth = 297;
//                page.PaperHeight = 210;
//                page.LeftMargin = page.RightMargin = 8;
//                page.TopMargin = page.BottomMargin = 8;
//                report.Pages.Add(page);

//                report.RegisterData(table, "Machines");
//                report.GetDataSource("Machines").Enabled = true;

//                float pageWidth = 281f * Mm;

//                BuildTitle(page, pageWidth, filterLineName);
//                BuildColumnHeader(page, pageWidth);
//                BuildGroupAndDataRows(page, pageWidth, report);
//                BuildPageFooter(page, pageWidth);

//                report.Prepare();

//                using var ms = new MemoryStream();
//                report.Export(new PDFSimpleExport(), ms);
//                return ms.ToArray();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to generate LineMonitor PDF report");
//                throw;
//            }
//        }

//        private void BuildTitle(ReportPage page, float pageWidth, string filterLineName)
//        {
//            var title = new ReportTitleBand { Name = "ReportTitle1", Width = pageWidth, Height = 16 * Mm };
//            page.Bands.Add(title);

//            title.Objects.Add(new TextObject
//            {
//                Bounds = new RectangleF(0, 0, pageWidth, 7 * Mm),
//                Text = "Virtual Sewing Unit - Machine Status Report",
//                Font = new Font("Arial", 16, FontStyle.Bold),
//                HorzAlign = HorzAlign.Center
//            });

//            title.Objects.Add(new TextObject
//            {
//                Bounds = new RectangleF(0, 7 * Mm, pageWidth, 5 * Mm),
//                Text = $"Site: Kathore | Unit #1 | Printed: {DateTime.Now:g}   |   Filter: " +
//                       (string.IsNullOrEmpty(filterLineName) ? "All Lines" : filterLineName),
//                Font = new Font("Arial", 9),
//                HorzAlign = HorzAlign.Center,
//                TextColor = Color.Gray
//            });
//        }

//        private void BuildColumnHeader(ReportPage page, float pageWidth)
//        {
//            var header = new PageHeaderBand { Name = "PageHeader1", Width = pageWidth, Height = 6 * Mm };
//            page.Bands.Add(header);

//            float x = 0;
//            AddHeaderCell(header, ref x, ColMachine, "Machine");
//            AddHeaderCell(header, ref x, ColOperation, "Operation");
//            AddHeaderCell(header, ref x, ColOperator, "Operator");
//            AddHeaderCell(header, ref x, ColScanIn, "Scan In", HorzAlign.Center);
//            AddHeaderCell(header, ref x, ColScanOut, "Scan Out", HorzAlign.Center);
//            AddHeaderCell(header, ref x, ColDuration, "Duration", HorzAlign.Center);
//            AddHeaderCell(header, ref x, ColPieces, "Pieces", HorzAlign.Center);
//            AddHeaderCell(header, ref x, ColEfficiency, "Efficiency", HorzAlign.Center);
//            AddHeaderCell(header, ref x, ColStatus, "Status", HorzAlign.Center);
//        }

//        private void AddHeaderCell(PageHeaderBand band, ref float xMm, float widthMm, string text,
//            HorzAlign align = HorzAlign.Left)
//        {
//            band.Objects.Add(new TextObject
//            {
//                Bounds = new RectangleF(xMm * Mm, 0, widthMm * Mm, band.Height),
//                Text = text,
//                Font = new Font("Arial", 8.5f, FontStyle.Bold),
//                FillColor = Color.FromArgb(226, 232, 240),
//                Border =
//    {
//        Lines = BorderLines.All,
//        Width = 0.5f,
//        Color = Color.FromArgb(148, 163, 184)
//    },
//                VertAlign = VertAlign.Center,
//                HorzAlign = align
//            });
//            xMm += widthMm;
//        }

//        private void BuildGroupAndDataRows(ReportPage page, float pageWidth, Report report)
//        {
//            var groupHeader = new GroupHeaderBand
//            {
//                Name = "LineGroup",
//                Width = pageWidth,
//                Height = 8 * Mm,
//                Condition = "[Machines.LineName]"
//            };

//            groupHeader.Objects.Add(new TextObject
//            {
//                Bounds = new RectangleF(0, 0, pageWidth, 8 * Mm),
//                Text = "[Machines.LineName]   -   [Machines.LineActiveCount] Active / " +
//           "[Machines.LineTotalMachines] Machines   -   Avg Eff: [Machines.LineAvgEfficiency]%",
//                Font = new Font("Arial", 11, FontStyle.Bold),
//                FillColor = Color.FromArgb(79, 70, 229),
//                TextColor = Color.White,
//                VertAlign = VertAlign.Center,
//                //Padding = new FastReport.Utils.Padding(8, 0, 0, 0)
//            });

//            groupHeader.GroupFooter = new GroupFooterBand { Name = "LineGroupFooter", Height = 2 * Mm };

//            var dataBand = new DataBand
//            {
//                Name = "MachinesData",
//                Width = pageWidth,
//                Height = 7 * Mm,
//                DataSource = report.GetDataSource("Machines")
//            };

//            float x = 0;
//            AddDataCell(dataBand, ref x, ColMachine, "[Machines.MachineTagNo]", bold: true);
//            AddDataCell(dataBand, ref x, ColOperation, "[Machines.OperationName]");
//            AddDataCell(dataBand, ref x, ColOperator, "[Machines.EmpId]");
//            AddDataCell(dataBand, ref x, ColScanIn, "[Machines.ScanInTime]", HorzAlign.Center);
//            AddDataCell(dataBand, ref x, ColScanOut, "[Machines.ScanOutTime]", HorzAlign.Center);
//            AddDataCell(dataBand, ref x, ColDuration, "[Machines.Duration]", HorzAlign.Center);
//            AddDataCell(dataBand, ref x, ColPieces, "[Machines.PiecesCount]", HorzAlign.Center);
//            AddDataCell(dataBand, ref x, ColEfficiency, "[Machines.EfficiencyPercentage]%", HorzAlign.Center, bold: true);
//            AddDataCell(dataBand, ref x, ColStatus, "[Machines.ScanStatus]", HorzAlign.Center, bold: true, size: 7.5f);

//            // This is the linkage that makes grouping actually work:
//            // the DataBand becomes this group's repeating child.
//            groupHeader.Data = dataBand;

//            page.Bands.Add(groupHeader);
//        }

//        private void AddDataCell(DataBand band, ref float xMm, float widthMm, string text,
//            HorzAlign align = HorzAlign.Left, bool bold = false, float size = 8f)
//        {
//            band.Objects.Add(new TextObject
//            {
//                Bounds = new RectangleF(xMm * Mm, 0, widthMm * Mm, band.Height),
//                Text = text,
//                Font = new Font("Arial", size, bold ? FontStyle.Bold : FontStyle.Regular),
//                Border = { Lines = BorderLines.Bottom, Width = 0.5f, Color = Color.FromArgb(226, 232, 240) },
//                VertAlign = VertAlign.Center,
//                HorzAlign = align,
//               // Padding = new FastReport.Utils.Padding(8, 0, 0, 0)
//            });
//            xMm += widthMm;
//        }

//        private void BuildPageFooter(ReportPage page, float pageWidth)
//        {
//            var footer = new PageFooterBand { Name = "PageFooter1", Width = pageWidth, Height = 5 * Mm };
//            page.Bands.Add(footer);

//            footer.Objects.Add(new TextObject
//            {
//                Bounds = new RectangleF(0, 0, pageWidth, 5 * Mm),
//                Text = "Page [Page#] of [TotalPages#]",
//                HorzAlign = HorzAlign.Right,
//                Font = new Font("Arial", 8)
//            });
//        }
//    }
//}


using FastReport;
using FastReport.Export.PdfSimple;
using System.Drawing;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
using Virtual_Sweing_Unit_Web_Based.Models.Reporting;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class LineMonitorReportService : ILineMonitorReportService
    {
        private readonly ILogger<LineMonitorReportService> _logger;

        // mm -> FastReport internal units
        private const float Mm = 3.7795275590551181f;

        // Column layout (mm), fits A4 landscape
        private const float ColSerial = 10f;
        private const float ColMachine = 35f;
        private const float ColOperation = 55f;
        private const float ColOperator = 35f;
        private const float ColScanIn = 25f;
        private const float ColScanOut = 25f;
        private const float ColDuration = 25f;
        private const float ColPieces = 20f;
        private const float ColEfficiency = 25f;
        private const float ColStatus = 20f;

        public LineMonitorReportService(ILogger<LineMonitorReportService> logger)
        {
            _logger = logger;
        }

        public byte[] GeneratePdf(List<LineDto> lines, string filterLineName)
        {
            var rows = LineMonitorReportMapper.Flatten(lines);
            var table = LineMonitorReportMapper.ToDataTable(rows);

            using var report = new Report();
            try
            {
                var page = new ReportPage { Name = "Page1", Landscape = true };
                page.PaperWidth = 297;
                page.PaperHeight = 210;
                page.LeftMargin = page.RightMargin = 8;
                page.TopMargin = page.BottomMargin = 8;
                report.Pages.Add(page);

                report.RegisterData(table, "Machines");
                report.GetDataSource("Machines").Enabled = true;

                float pageWidth = 281f * Mm;

                BuildTitle(page, pageWidth, filterLineName);
                BuildColumnHeader(page, pageWidth);
                BuildGroupAndDataRows(page, pageWidth, report);
                BuildPageFooter(page, pageWidth);

                report.Prepare();

                using var ms = new MemoryStream();
                report.Export(new PDFSimpleExport(), ms);
                return ms.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate LineMonitor PDF report");
                throw;
            }
        }

        private void BuildTitle(ReportPage page, float pageWidth, string filterLineName)
        {
            var title = new ReportTitleBand { Name = "ReportTitle1", Width = pageWidth, Height = 10 * Mm };
            page.ReportTitle= title;
            //page.Bands.Add(title);

            // Date / time – left aligned
            title.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(0, 0, pageWidth / 3, title.Height),
                Text = DateTime.Now.ToString("g"),
                Font = new Font("Arial", 8),
                VertAlign = VertAlign.Center,
                HorzAlign = HorzAlign.Left
            });

            // Title – center
            title.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(pageWidth / 3, 0, pageWidth / 3, title.Height),
                Text = "Line Monitor",
                Font = new Font("Arial", 14, FontStyle.Bold),
                VertAlign = VertAlign.Center,
                HorzAlign = HorzAlign.Center
            });

            // Page number – right aligned
            title.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(2 * pageWidth / 3, 0, pageWidth / 3, title.Height),
                Text = "Page [Page#]",
                Font = new Font("Arial", 8),
                VertAlign = VertAlign.Center,
                HorzAlign = HorzAlign.Right
            });
        }

        private void BuildColumnHeader(ReportPage page, float pageWidth)
        {
            var header = new PageHeaderBand { Name = "PageHeader1", Width = pageWidth, Height = 6 * Mm };
            page.PageHeader = header;

            //page.Bands.Add(header);

            float x = 0;
            AddHeaderCell(header, ref x, ColSerial, "S#", HorzAlign.Center);
            AddHeaderCell(header, ref x, ColMachine, "Machine Tag No");
            AddHeaderCell(header, ref x, ColOperation, "Operation");
            AddHeaderCell(header, ref x, ColOperator, "Employee");
            AddHeaderCell(header, ref x, ColScanIn, "Scan In", HorzAlign.Center);
            AddHeaderCell(header, ref x, ColScanOut, "Scan Out", HorzAlign.Center);
            AddHeaderCell(header, ref x, ColDuration, "Duration", HorzAlign.Center);
            AddHeaderCell(header, ref x, ColPieces, "Pieces", HorzAlign.Center);
            AddHeaderCell(header, ref x, ColEfficiency, "Efficiency", HorzAlign.Center);
            AddHeaderCell(header, ref x, ColStatus, "Status", HorzAlign.Center);
        }

        private void AddHeaderCell(PageHeaderBand band, ref float xMm, float widthMm, string text,
            HorzAlign align = HorzAlign.Left)
        {
            band.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(xMm * Mm, 0, widthMm * Mm, band.Height),
                Text = text,
                Font = new Font("Arial", 8.5f, FontStyle.Bold),
                FillColor = Color.FromArgb(226, 232, 240),
                Border = {
                    Lines = BorderLines.All,
                    Width = 0.5f,
                    Color = Color.FromArgb(148, 163, 184)
                },
                VertAlign = VertAlign.Center,
                HorzAlign = align
            });
            xMm += widthMm;
        }

        private void BuildGroupAndDataRows(ReportPage page, float pageWidth, Report report)
        {
            // ---- Group header (line name) ----
            var groupHeader = new GroupHeaderBand
            {
                Name = "LineGroup",
                Width = pageWidth,
                Height = 8 * Mm,
                Condition = "[Machines.LineName]"
            };

            groupHeader.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(0, 0, pageWidth, 8 * Mm),
                Text = "[Machines.LineName]   -   [Machines.LineActiveCount] Active / " +
                       "[Machines.LineTotalMachines] Machines   -   Avg Eff: [Machines.LineAvgEfficiency]%",
                Font = new Font("Arial", 11, FontStyle.Bold),
                FillColor = Color.FromArgb(79, 70, 229),
                TextColor = Color.White,
                VertAlign = VertAlign.Center
            });

            groupHeader.GroupFooter = new GroupFooterBand { Name = "LineGroupFooter", Height = 2 * Mm };

            // ---- Data rows ----
            var dataBand = new DataBand
            {
                Name = "MachinesData",
                Width = pageWidth,
                Height = 7 * Mm,
                DataSource = report.GetDataSource("Machines")
            };

            float x = 0;

            // Serial number – uses built‑in [Row#] which resets per group automatically
            dataBand.Objects.Add(new TextObject
            {
                Name = "SNoText",
                Bounds = new RectangleF(x * Mm, 0, ColSerial * Mm, dataBand.Height),
                Text = "[Row#]",
                Font = new Font("Arial", 8),
                VertAlign = VertAlign.Center,
                HorzAlign = HorzAlign.Center,
                Border = { Lines = BorderLines.Bottom, Width = 0.5f, Color = Color.FromArgb(226, 232, 240) }
            });
            x += ColSerial;

            // All other data cells
            AddDataCell(dataBand, ref x, ColMachine, "[Machines.MachineTagNo]", bold: true);
            AddDataCell(dataBand, ref x, ColOperation, "[Machines.OperationName]");
            AddDataCell(dataBand, ref x, ColOperator, "[Machines.EmpId]");
            AddDataCell(dataBand, ref x, ColScanIn, "[Machines.ScanInTime]", HorzAlign.Center);
            AddDataCell(dataBand, ref x, ColScanOut, "[Machines.ScanOutTime]", HorzAlign.Center);
            AddDataCell(dataBand, ref x, ColDuration, "[Machines.Duration]", HorzAlign.Center);
            AddDataCell(dataBand, ref x, ColPieces, "[Machines.PiecesCount]", HorzAlign.Center);
            AddDataCell(dataBand, ref x, ColEfficiency, "[Machines.EfficiencyPercentage]%", HorzAlign.Center, bold: true);
            AddDataCell(dataBand, ref x, ColStatus, "[Machines.ScanStatus]", HorzAlign.Center, bold: true, size: 7.5f);

            // ---- Conditional highlighting: green background for active rows ----
            var highlight = new HighlightCondition();
            highlight.Expression = "[Machines.ScanStatus] == \"Active\"";
            highlight.Fill = new SolidFill(Color.LightGreen);
            highlight.ApplyFill = true;
            // Apply the same condition to every object in the data band
            foreach (ReportComponentBase obj in dataBand.Objects)
            {
                if (obj is TextObject textObj)
                    textObj.Highlight.Add(highlight);
            }

            // Link the data band to the group header
            groupHeader.Data = dataBand;

            page.Bands.Add(groupHeader);
        }

        private void AddDataCell(DataBand band, ref float xMm, float widthMm, string text,
            HorzAlign align = HorzAlign.Left, bool bold = false, float size = 8f)
        {
            band.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(xMm * Mm, 0, widthMm * Mm, band.Height),
                Text = text,
                Font = new Font("Arial", size, bold ? FontStyle.Bold : FontStyle.Regular),
                Border = { Lines = BorderLines.Bottom, Width = 0.5f, Color = Color.FromArgb(226, 232, 240) },
                VertAlign = VertAlign.Center,
                HorzAlign = align
            });
            xMm += widthMm;
        }

        private void BuildPageFooter(ReportPage page, float pageWidth)
        {
            var footer = new PageFooterBand { Name = "PageFooter1", Width = pageWidth, Height = 5 * Mm };
            page.PageFooter = footer;
            //page.Bands.Add(footer);
            footer.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(0, 0, pageWidth, 5 * Mm),
                Text = "Page [Page#] of [TotalPages#]",
                HorzAlign = HorzAlign.Right,
                Font = new Font("Arial", 8)
            });
        }
    }
}