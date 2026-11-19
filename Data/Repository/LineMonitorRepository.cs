using Dapper;
using Microsoft.Extensions.Logging;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
using System.Globalization;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    
    public class LineMonitorRepository : ILineMonitorRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<LineMonitorRepository> _logger;
        private readonly IWebHostEnvironment _env;

        public LineMonitorRepository(
            ILogger<LineMonitorRepository> logger, IWebHostEnvironment env,
            SapHanaConnectionFactory connectionFactory)
        {
            _env = env;
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        // Models currently running on each line (unchanged: still driven by zpp_vs_model_asg)
        private const string LineModelsSql = @"
SELECT DISTINCT
    a.line_id          AS LineId,
    md.model_master_id AS ModelMasterId,
    md.model_code      AS ModelCode,
    md.model_name      AS ModelName
FROM zpp_vs_model_asg AS a
JOIN zpp_vs_model     AS md
    ON md.model_master_id = a.model_master_id
WHERE a.is_active  = 1
  AND md.is_active = 1
ORDER BY a.line_id, md.model_name";


        private const string MachinesSql = @"
SELECT 
    l.line_id        AS LineId,
    l.line_name      AS LineName,

    m.machine_id     AS MachineId,
    m.machine_tagno  AS MachineTagNo,
    m.machine_model  AS MachineModel,
x.is_add_mch AS IsAddMch,

    mt.type_name     AS MachineType,

    o.op_m_id        AS OperationId,
    o.op_name        AS OperationName,

    s.scan_id        AS ScanId,
    s.emp_id         AS EmpId,
    s.scan_in_time   AS ScanInTimeStr,
    s.scan_out_time  AS ScanOutTimeStr,
    s.duration       AS DurationStr,

    el.empname       AS EmpName,
    el.skillset      AS SkillSet,

    mdl.model_name,
    mdl.is_active           AS is_model_active,
    mdl.model_description,
    mdl.model_code,
    mdl.category,

    mo.mdl_op_id            AS model_op_mapid,
    mo.seq_ordr             AS sequence_order

FROM zpp_vs_machines AS m

JOIN ZPP_VS_LINE AS l 
    ON l.line_id = m.current_id

LEFT JOIN zpp_vs_machtyp mt 
    ON m.type_id = mt.type_id

JOIN zpp_vs_mdlopmach AS x
    ON x.machine_id = m.machine_id
    AND (x.end_date IS NULL OR x.end_date = 0 OR x.end_date > TO_BIGINT(TO_VARCHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')))

JOIN zpp_vs_model_asg AS a
    ON a.assignment_id = x.asg_id
    AND a.is_active = 1
    AND a.line_id = m.current_id

JOIN zpp_vs_modl_op_n AS mo 
    ON mo.mdl_op_id = x.mdl_op_id 
    AND TRIM(mo.is_active) = '1'

JOIN zpp_vs_op_master AS o 
    ON o.op_m_id = mo.op_m_id

JOIN zpp_vs_model AS mdl 
    ON mdl.model_master_id = a.model_master_id 
    AND mdl.is_active = 1

LEFT JOIN zpp_vs_emp_scnlg AS s
    ON s.machine_id = m.machine_id
    AND (s.scan_out_time = 0 OR s.scan_out_time IS NULL)

LEFT JOIN zpp_emplist AS el 
    ON el.empno = s.emp_id

ORDER BY 
    l.line_id,
    m.machine_id,
    mo.seq_ordr,
    s.scan_in_time DESC
";

        public async Task<LineMonitorResponseDto> GetProductionStatusAsync()
        {
            var response = new LineMonitorResponseDto();
            var lines = await GetLinesWithMachinesAsync();

            response.Lines = lines;
            response.TotalMachines = lines.Sum(l => l.Machines.Count);
            response.ActiveMachines = lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "ACTIVE"));
            response.RunningMachines = response.ActiveMachines;
            response.ClosedMachines = lines.Sum(l => l.Machines.Count(m => m.ScanStatus == "COMPLETED"));

            return response;
        }

        public async Task<List<LineDto>> GetLinesWithMachinesAsync()
        {
            try
            {
                var (flatResults, lineModels) = await _connectionFactory.WithConnectionAsync(async conn =>
                {
                    var flat = (await conn.QueryAsync<MachineLineFlatDto>(MachinesSql, commandTimeout: 60)).ToList();
                    var models = (await conn.QueryAsync<LineModelFlatDto>(LineModelsSql, commandTimeout: 60)).ToList();
                    return (flat, models);
                });

                return GroupLinesWithMachines(flatResults, lineModels);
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

            foreach (var group in flatResults.GroupBy(r => r.LineId))
            {
                if (!int.TryParse(group.Key, out int lineIdInt))
                {
                    _logger?.LogWarning("Non-numeric LineId skipped: {LineId}", group.Key);
                    continue;
                }

                modelsByLine.TryGetValue(group.Key?.Trim() ?? string.Empty, out var models);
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
                    var effectiveStatus = hasActiveScan ? "ACTIVE" : "INACTIVE";

                    line.Machines.Add(new MachineCardDto
                    {
                        MachineTagNo = item.MachineTagNo,
                        MachineType = item.MachineType ?? "Unknown",
                        OperationName = item.OperationName ?? "No Operation",
                        MachineModel = item.MachineModel,
                        IsAddMch = string.IsNullOrWhiteSpace(item.IsAddMch)? "0": item.IsAddMch.Trim(),
                        EmpId = item.EmpId,
                        ScanInTime = scanIn,
                        ScanOutTime = scanOut,
                        ScanStatus = effectiveStatus,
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

        private static List<string> ParseSkillSet(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<string>();

            return raw
                .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Helper: YYYYMMDDHHMMSS -> DateTime
        private DateTime? ParseSapTimestamp(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "0") return null;

            try
            {
                return DateTime.ParseExact(value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            }
            catch
            {
                _logger?.LogWarning("Invalid SAP timestamp: {Value}", value);
                return null;
            }
        }

        // Helper: DECIMAL string -> int minutes
        private int? ParseSapDuration(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "0") return null;
            return int.TryParse(value, out int dur) ? dur : null;
        }
    }

    /// <summary>
    /// Flat DTO for Dapper auto-mapping - properties match SQL column aliases (PascalCase).
    /// Extra columns in the SELECT (model_name, category, ...) are ignored by Dapper.
    /// </summary>
    internal class MachineLineFlatDto
    {
        public string LineId { get; set; }
        public string LineName { get; set; }
        public string MachineId { get; set; }
        public string MachineTagNo { get; set; }
        public string MachineModel { get; set; }
        public string MachineType { get; set; }
        public string OperationId { get; set; }
        public string OperationName { get; set; }
        public string ScanId { get; set; }
        public string EmpId { get; set; }
        public string SkillSet { get; set; }
        public string ScanInTimeStr { get; set; }
        public string ScanOutTimeStr { get; set; }
        public string DurationStr { get; set; }
        public string EmpName { get; set; }
        public string? IsAddMch { get; set; }
    }

    internal class LineModelFlatDto
    {
        public string LineId { get; set; }
        public string ModelMasterId { get; set; }
        public string ModelCode { get; set; }
        public string ModelName { get; set; }
    }
}