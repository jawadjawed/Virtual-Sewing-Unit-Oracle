using System.Data;

namespace Virtual_Sweing_Unit_Web_Based.Models.Reporting
{
    public class LineMonitorReportRow
    {
        public string LineName { get; set; }
        public int LineActiveCount { get; set; }
        public int LineTotalMachines { get; set; }
        public decimal LineAvgEfficiency { get; set; }

        public string MachineTagNo { get; set; }
        public string MachineType { get; set; }
        public string OperationName { get; set; }
        public string EmpId { get; set; }
        public string ScanInTime { get; set; }
        public string ScanOutTime { get; set; }
        public string Duration { get; set; }
        public int PiecesCount { get; set; }
        public int EfficiencyPercentage { get; set; }
        public string ScanStatus { get; set; }
    }

    public static class LineMonitorReportMapper
    {
        public static List<LineMonitorReportRow> Flatten(List<DTO.LineMonitor.LineDto> lines)
        {
            var rows = new List<LineMonitorReportRow>();

            foreach (var line in lines)
            {
                foreach (var m in line.Machines)
                {
                    string duration;
                    if (m.DurationMinutes.HasValue)
                    {
                        var h = m.DurationMinutes.Value / 60;
                        var mm = m.DurationMinutes.Value % 60;
                        duration = h > 0 ? $"{h}h {mm}m" : $"{mm}m";
                    }
                    else if (m.ScanStatus == "ACTIVE" && m.ScanInTime.HasValue)
                    {
                        var mins = (int)(DateTime.Now - m.ScanInTime.Value).TotalMinutes;
                        var h = mins / 60; var mm = mins % 60;
                        duration = h > 0 ? $"{h}h {mm}m" : $"{mm}m";
                    }
                    else duration = "-";

                    rows.Add(new LineMonitorReportRow
                    {
                        LineName = line.LineName,
                        LineActiveCount = line.ActiveCount,
                        LineTotalMachines = line.Machines.Count,
                        LineAvgEfficiency = line.AvgEfficiency,
                        MachineTagNo = m.MachineTagNo,
                        MachineType = m.MachineType,
                        OperationName = m.OperationName ?? "No Operation",
                        EmpId = string.IsNullOrEmpty(m.EmpId) ? "Unassigned" : m.EmpId,
                        ScanInTime = m.ScanInTime?.ToString("HH:mm") ?? "--:--",
                        ScanOutTime = m.ScanOutTime?.ToString("HH:mm") ?? "--:--",
                        Duration = duration,
                        PiecesCount = m.PiecesCount ?? 0,
                        EfficiencyPercentage = (int)(m.EfficiencyPercentage ?? 0),
                        ScanStatus = m.ScanStatus
                    });
                }
            }
            return rows;
        }

        public static DataTable ToDataTable(List<LineMonitorReportRow> rows)
        {
            var dt = new DataTable("Machines");
            dt.Columns.Add("LineName", typeof(string));
            dt.Columns.Add("LineActiveCount", typeof(int));
            dt.Columns.Add("LineTotalMachines", typeof(int));
            dt.Columns.Add("LineAvgEfficiency", typeof(decimal));
            dt.Columns.Add("MachineTagNo", typeof(string));
            dt.Columns.Add("MachineType", typeof(string));
            dt.Columns.Add("OperationName", typeof(string));
            dt.Columns.Add("EmpId", typeof(string));
            dt.Columns.Add("ScanInTime", typeof(string));
            dt.Columns.Add("ScanOutTime", typeof(string));
            dt.Columns.Add("Duration", typeof(string));
            dt.Columns.Add("PiecesCount", typeof(int));
            dt.Columns.Add("EfficiencyPercentage", typeof(int));
            dt.Columns.Add("ScanStatus", typeof(string));

            foreach (var r in rows)
            {
                dt.Rows.Add(
                    r.LineName, r.LineActiveCount, r.LineTotalMachines, r.LineAvgEfficiency,
                    r.MachineTagNo, r.MachineType, r.OperationName, r.EmpId,
                    r.ScanInTime, r.ScanOutTime, r.Duration, r.PiecesCount,
                    r.EfficiencyPercentage, r.ScanStatus);
            }
            return dt;
        }
    }
}