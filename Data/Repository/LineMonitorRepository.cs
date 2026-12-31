using System.Globalization;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public class LineMonitorRepository : ILineMonitorRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly ILogger<LineMonitorRepository> _logger;

        public LineMonitorRepository(IApplicationDbContext db, ILogger<LineMonitorRepository> logger)
        {
            _db = db;
            _logger = logger;
        }

        // Oracle: no "AS" before table aliases; ORDER BY uses select-list aliases.
        private const string LineModelsSql = @"
SELECT DISTINCT
       TO_CHAR(a.flow)             AS LineId,
       TO_CHAR(md.model_master_id) AS ModelMasterId,
       md.model_code               AS ModelCode,
       md.model_name               AS ModelName
  FROM zpp_vs_model_asg a
  JOIN zpp_vs_model md
    ON md.model_master_id = a.modle_master_id
 WHERE a.is_active  = 1
   AND (a.end_date IS NULL OR a.end_date > SYSDATE)
   AND md.is_active = 1
 ORDER BY LineId, ModelName";

        private const string MachinesSql = @"
SELECT
       TO_CHAR(l.line_id)        AS LineId,
       l.line_name               AS LineName,

       TO_CHAR(m.machine_id)     AS MachineId,
       m.machine_tagno           AS MachineTagNo,
       m.machine_model           AS MachineModel,
       TO_CHAR(x.is_add_mach)    AS IsAddMch,

       mt.type_name              AS MachineType,

       TO_CHAR(o.op_m_id)        AS OperationId,
       o.op_name                 AS OperationName,

       TO_CHAR(s.scan_id)        AS ScanId,
       TO_CHAR(s.emp_id)         AS EmpId,
       TO_CHAR(s.scan_in_time,  'YYYYMMDDHH24MISS') AS ScanInTimeStr,
       TO_CHAR(s.scan_out_time, 'YYYYMMDDHH24MISS') AS ScanOutTimeStr,

       -- no DURATION column in Oracle: elapsed minutes of the open scan
       CASE WHEN s.scan_in_time IS NOT NULL
            THEN TO_CHAR(ROUND((SYSDATE - s.scan_in_time) * 1440))
       END                       AS DurationStr,

       el.empname                AS EmpName,
       TO_CHAR(el.skill_set)     AS SkillSet

  FROM zpp_vs_machines m

  JOIN zpp_vs_line l
    ON l.line_id = m.current_id

  LEFT JOIN zpp_vs_machtyp mt
    ON mt.type_id = m.type_id

  JOIN zpp_vs_mdlopmach x
    ON x.machine_id = m.machine_id
   AND (x.end_date IS NULL OR x.end_date > SYSDATE)

  JOIN zpp_vs_model_asg a
    ON a.assignment_id = x.asg_id
   AND a.is_active = 1
   AND a.flow      = m.current_id

  JOIN zpp_vs_modl_op_n mo
    ON mo.mdl_op_id = x.mdl_op_id

  JOIN zpp_vs_op_master o
    ON o.op_m_id = mo.op_m_id

  JOIN zpp_vs_model mdl
    ON mdl.model_master_id = a.modle_master_id
   AND mdl.is_active = 1

  LEFT JOIN zpp_vs_emp_scnlg s
    ON s.machine_id = m.machine_id
   AND s.scan_out_time IS NULL

  LEFT JOIN zpp_emplist el
    ON el.empno = s.emp_id

 ORDER BY l.line_id,
          m.machine_id,
          mo.seq_ordr,
          s.scan_in_time DESC NULLS LAST";

        public async Task<LineMonitorResponseDto> GetProductionStatusAsync()
        {
            var lines = await GetLinesWithMachinesAsync();

            var response = new LineMonitorResponseDto
            {
                Lines = lines,
                TotalMachines = lines.Sum(l => l.Machines.Count),
                ActiveMachines = lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "ACTIVE")),
                ClosedMachines = lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "COMPLETED"))
            };
            response.RunningMachines = response.ActiveMachines;

            return response;
        }

        public async Task<List<LineDto>> GetLinesWithMachinesAsync()
        {
            try
            {
                // Each call opens its own connection, so the two queries can run in parallel.
                var flatTask = _db.QueryAsync<MachineLineFlatDto>(MachinesSql);
                var modelsTask = _db.QueryAsync<LineModelFlatDto>(LineModelsSql);
                await Task.WhenAll(flatTask, modelsTask);

                return GroupLinesWithMachines(flatTask.Result.ToList(), modelsTask.Result.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetLinesWithMachinesAsync");
                throw;
            }
        }

        private List<LineDto> GroupLinesWithMachines(
            List<MachineLineFlatDto> flatResults,
            List<LineModelFlatDto> lineModels)
        {
            var lines = new List<LineDto>();

            var modelsByLine = lineModels
                .Where(x => !string.IsNullOrWhiteSpace(x.LineId) && !string.IsNullOrWhiteSpace(x.ModelName))
                .GroupBy(x => x.LineId.Trim())
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => x.ModelName.Trim())
                          .Distinct(StringComparer.OrdinalIgnoreCase)
                          .ToList());

            foreach (var group in flatResults.GroupBy(r => r.LineId?.Trim()))
            {
                if (!int.TryParse(group.Key, out int lineIdInt))
                {
                    _logger.LogWarning("Non-numeric LineId skipped: {LineId}", group.Key);
                    continue;
                }

                modelsByLine.TryGetValue(group.Key ?? string.Empty, out var models);
                models ??= new List<string>();

                var line = new LineDto
                {
                    LineId = lineIdInt,
                    LineName = group.First().LineName,
                    Models = models,
                    ModelName = string.Join(", ", models),
                    Machines = new List<MachineCardDto>()
                };

                foreach (var item in group)
                {
                    var scanIn = ParseSapTimestamp(item.ScanInTimeStr);
                    var scanOut = ParseSapTimestamp(item.ScanOutTimeStr);
                    var duration = ParseSapDuration(item.DurationStr);

                    // ACTIVE only if there is an open scan (operator present)
                    bool hasActiveScan = !string.IsNullOrEmpty(item.EmpId) &&
                                         scanIn.HasValue &&
                                         !scanOut.HasValue;

                    line.Machines.Add(new MachineCardDto
                    {
                        MachineTagNo = item.MachineTagNo,
                        MachineType = item.MachineType ?? "Unknown",
                        OperationName = item.OperationName ?? "No Operation",
                        MachineModel = item.MachineModel,
                        IsAddMch = string.IsNullOrWhiteSpace(item.IsAddMch) ? "0" : item.IsAddMch.Trim(),
                        EmpId = item.EmpId,
                        ScanInTime = scanIn,
                        ScanOutTime = scanOut,
                        ScanStatus = hasActiveScan ? "ACTIVE" : "INACTIVE",
                        DurationMinutes = duration,
                        PiecesCount = 0,
                        EfficiencyPercentage = 0,
                        OperatorImageUrl = string.IsNullOrEmpty(item.EmpId)
                            ? "/images/default-avatar.png"
                            : $"/employee-images/{item.EmpId}.jpg",
                        SkillMatrix = ParseSkillSet(item.SkillSet)
                    });
                }

                line.ActiveCount = line.Machines.Count(m => m.ScanStatus == "ACTIVE");
                line.AvgEfficiency = line.Machines.Any()
                    ? (decimal)line.Machines.Average(m => m.EfficiencyPercentage ?? 0)
                    : 0;

                lines.Add(line);
            }

            return lines;
        }

        private static List<string> ParseSkillSet(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<string>();

            return [.. raw
                .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        // YYYYMMDDHH24MISS -> DateTime
        private DateTime? ParseSapTimestamp(string? value)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v) || v == "0") return null;

            if (DateTime.TryParseExact(v, "yyyyMMddHHmmss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt;

            _logger.LogWarning("Invalid timestamp: {Value}", value);
            return null;
        }

        // Oracle NUMBER may come back as "12.5"; round instead of dropping it.
        private static int? ParseSapDuration(string? value)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v) || v == "0") return null;

            return decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)
                ? (int)Math.Round(d)
                : null;
        }
    }

    internal class MachineLineFlatDto
    {
        public string? LineId { get; set; }
        public string? LineName { get; set; }
        public string? MachineId { get; set; }
        public string? MachineTagNo { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineType { get; set; }
        public string? OperationId { get; set; }
        public string? OperationName { get; set; }
        public string? ScanId { get; set; }
        public string? EmpId { get; set; }
        public string? SkillSet { get; set; }
        public string? ScanInTimeStr { get; set; }
        public string? ScanOutTimeStr { get; set; }
        public string? DurationStr { get; set; }
        public string? EmpName { get; set; }
        public string? IsAddMch { get; set; }
    }

    internal class LineModelFlatDto
    {
        public string LineId { get; set; } = "";
        public string? ModelMasterId { get; set; }
        public string? ModelCode { get; set; }
        public string ModelName { get; set; } = "";
    }
}