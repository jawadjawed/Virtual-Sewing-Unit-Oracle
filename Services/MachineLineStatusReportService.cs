
using FastReport;
using FastReport.Export.PdfSimple;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class MachineLineStatusReportService : IMachineLineStatusReportService
    {
        private readonly ILogger<MachineLineStatusReportService> _logger;

        private const float Mm = 3.7795275590551181f;

        // Total printable width = 281 mm
        private const float ColSerial = 12f;
        private const float ColMachine = 50f;
        private const float ColBrand = 45f;
        private const float ColType = 50f;
        private const float ColOperation = 70f;
        private const float ColStatus = 54f;

        public MachineLineStatusReportService(
            ILogger<MachineLineStatusReportService> logger)
        {
            _logger = logger;
        }

        public byte[] GeneratePdf(
            List<MachineLineStatusDto> machines,
            string lineName,
            string status)
        {
            var table = CreateDataTable(machines);

            using var report = new Report();

            try
            {
                var page = new ReportPage
                {
                    Name = "MachineLineStatusPage",
                    Landscape = true
                };

                page.PaperWidth = 297;
                page.PaperHeight = 210;
                page.LeftMargin = 8;
                page.RightMargin = 8;
                page.TopMargin = 8;
                page.BottomMargin = 8;

                report.Pages.Add(page);

                report.RegisterData(table, "Machines");
                report.GetDataSource("Machines").Enabled = true;

                float pageWidth = 281f * Mm;

                BuildTitle(page, pageWidth, lineName, status);
                BuildColumnHeader(page, pageWidth);
                BuildDataRows(page, pageWidth, report);
                BuildPageFooter(page, pageWidth);

                report.Prepare();

                using var ms = new MemoryStream();

                report.Export(new PDFSimpleExport(), ms);

                return ms.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to generate Machine Line Status PDF");

                throw;
            }
        }

        private DataTable CreateDataTable(
            List<MachineLineStatusDto> machines)
        {
            var table = new DataTable("Machines");

            table.Columns.Add("MachineTagNo", typeof(string));
            table.Columns.Add("BrandName", typeof(string));
            table.Columns.Add("MachineTypeName", typeof(string));
            table.Columns.Add("OperationName", typeof(string));
            table.Columns.Add("Status", typeof(string));

            foreach (var machine in machines)
            {
                table.Rows.Add(
                    machine.MachineTagNo ?? "",
                    machine.BrandName ?? "",
                    machine.MachineTypeName ?? "",
                    machine.OperationName ?? "",
                    machine.Status ?? ""
                );
            }

            return table;
        }

        private void BuildTitle(
            ReportPage page,
            float pageWidth,
            string lineName,
            string status)
        {
            var title = new ReportTitleBand
            {
                Name = "ReportTitle",
                Width = pageWidth,
                Height = 18 * Mm
            };

            page.ReportTitle = title;

            title.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(
                    0, 0, pageWidth, 8 * Mm),

                Text = "Machine Line Status Report",

                Font = new Font( "Arial", 16, FontStyle.Bold),

                HorzAlign = HorzAlign.Center,
                VertAlign = VertAlign.Center
            });

            title.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(
                    0, 9 * Mm, pageWidth, 6 * Mm),

                Text =
                    $"Line: {lineName}     |     Status: {status}     |     Printed: {DateTime.Now:g}",

                Font = new Font("Arial", 9),

                HorzAlign = HorzAlign.Center,
                VertAlign = VertAlign.Center,

                TextColor = Color.DimGray
            });
        }

        private void BuildColumnHeader(
            ReportPage page,
            float pageWidth)
        {
            var header = new PageHeaderBand
            {
                Name = "MachineColumnHeader",
                Width = pageWidth,
                Height = 8 * Mm
            };

            page.PageHeader = header;

            float x = 0;

            AddHeaderCell(
                header, ref x, ColSerial, "S#", HorzAlign.Center);

            AddHeaderCell(
                header, ref x, ColMachine, "Machine Tag No");

            AddHeaderCell(
                header, ref x, ColBrand, "Brand");

            AddHeaderCell(
                header, ref x, ColType, "Machine Type");

            AddHeaderCell(
                header, ref x, ColOperation, "Operation");

            AddHeaderCell(
                header, ref x, ColStatus, "Status", HorzAlign.Center);
        }

        private void AddHeaderCell(
            PageHeaderBand band,
            ref float xMm,
            float widthMm,
            string text,
            HorzAlign align = HorzAlign.Left)
        {
            band.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(
                    xMm * Mm,
                    0,
                    widthMm * Mm,
                    band.Height),

                Text = text,

                Font = new Font(
                    "Arial", 9, FontStyle.Bold),

                FillColor = Color.FromArgb(226, 232, 240),

                Border =
                {
                    Lines = BorderLines.All,
                    Width = 0.5f,
                    Color = Color.FromArgb(148, 163, 184)
                },

                HorzAlign = align,
                VertAlign = VertAlign.Center
            });

            xMm += widthMm;
        }

        private void BuildDataRows(
            ReportPage page,
            float pageWidth,
            Report report)
        {
            var dataBand = new DataBand
            {
                Name = "MachineData",
                Width = pageWidth,
                Height = 9 * Mm,
                DataSource = report.GetDataSource("Machines")
            };

            float x = 0;

            AddDataCell(
                dataBand, ref x, ColSerial,
                "[Row#]", HorzAlign.Center);

            AddDataCell(
                dataBand, ref x, ColMachine,
                "[Machines.MachineTagNo]", bold: true);

            AddDataCell(
                dataBand, ref x, ColBrand,
                "[Machines.BrandName]");

            AddDataCell(
                dataBand, ref x, ColType,
                "[Machines.MachineTypeName]");

            AddDataCell(
                dataBand, ref x, ColOperation,
                "[Machines.OperationName]");

            AddDataCell(
                dataBand, ref x, ColStatus,
                "[Machines.Status]",
                HorzAlign.Center,
                bold: true);

            page.Bands.Add(dataBand);
        }

        private void AddDataCell(
            DataBand band,
            ref float xMm,
            float widthMm,
            string text,
            HorzAlign align = HorzAlign.Left,
            bool bold = false)
        {
            band.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(
                    xMm * Mm,
                    0,
                    widthMm * Mm,
                    band.Height),

                Text = text,

                Font = new Font(
                    "Arial",
                    8.5f,
                    bold ? FontStyle.Bold : FontStyle.Regular),

                Border =
                {
                    Lines = BorderLines.Bottom,
                    Width = 0.5f,
                    Color = Color.FromArgb(226, 232, 240)
                },

                HorzAlign = align,
                VertAlign = VertAlign.Center
            });

            xMm += widthMm;
        }

        private void BuildPageFooter(
            ReportPage page,
            float pageWidth)
        {
            var footer = new PageFooterBand
            {
                Name = "MachinePageFooter",
                Width = pageWidth,
                Height = 6 * Mm
            };

            page.PageFooter = footer;

            footer.Objects.Add(new TextObject
            {
                Bounds = new RectangleF(
                    0, 0, pageWidth, 6 * Mm),

                Text = "Page [Page#] of [TotalPages#]",

                Font = new Font("Arial", 8),

                HorzAlign = HorzAlign.Right,
                VertAlign = VertAlign.Center
            });
        }
    }
}
