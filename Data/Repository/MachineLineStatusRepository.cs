using Dapper;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public class MachineLineStatusRepository : IMachineLineStatusRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly ILogger<MachineLineStatusRepository> _logger;

        public MachineLineStatusRepository(
            IApplicationDbContext db,
            ILogger<MachineLineStatusRepository> logger)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // Lines sort by their number; names without a number go last
        private const string LineOrderBy = @"
            TO_NUMBER(REGEXP_SUBSTR(LineName, '[0-9]+')) NULLS LAST,
            LineName";

        private const string MachineStatusCte = @"
    WITH machine_op AS (
        SELECT machine_id, operation_id, operation_name
        FROM (
            SELECT
                x.machine_id AS machine_id,
                o.op_m_id    AS operation_id,
                o.op_name    AS operation_name,
                ROW_NUMBER() OVER (
                    PARTITION BY x.machine_id
                    ORDER BY x.start_date DESC, x.mlom_id DESC
                ) AS rn
            FROM zpp_vs_mdlopmach x
            INNER JOIN zpp_vs_machines mc
                    ON mc.machine_id = x.machine_id
            INNER JOIN zpp_vs_model_asg a
                    ON a.assignment_id = x.asg_id
                   AND a.is_active = 1
                   AND a.flow= mc.current_id
            INNER JOIN zpp_vs_modl_op_n mo
                    ON mo.mdl_op_id = x.mdl_op_id
                  
            INNER JOIN zpp_vs_op_master o
                    ON o.op_m_id = mo.op_m_id
           WHERE x.end_date IS NULL
               OR x.end_date > SYSDATE
        ) t
        WHERE rn = 1
    ),
     machine_scan AS (
        SELECT machine_id, MIN(scan_id) AS scan_id
        FROM zpp_vs_emp_scnlg
        WHERE scan_out_time IS NULL
        GROUP BY machine_id
    ),
    machine_status AS (
        SELECT
            m.machine_id      AS MachineId,
            m.machine_tagno   AS MachineTagNo,
            m.machine_model   AS MachineModel,
            l.line_id         AS LineId,
            l.line_name       AS LineName,
            op.operation_id   AS OperationId,
            op.operation_name AS OperationName,
            b.brand_name      AS BrandName,
            t.type_name       AS MachineTypeName,
            CASE
                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NOT NULL THEN 'RUNNING'
                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NULL     THEN 'CLOSED'
                WHEN op.operation_id IS NULL     AND scn.scan_id IS NULL     THEN 'INACTIVE'
                ELSE 'UNKNOWN'
            END AS Status
        FROM zpp_vs_machines m
        INNER JOIN zpp_vs_line l ON m.current_id = l.line_id
        LEFT JOIN zpp_vs_machbrnd b ON m.brand_id = b.brand_id
        LEFT JOIN zpp_vs_machtyp  t ON m.type_id  = t.type_id
        LEFT JOIN machine_op   op  ON op.machine_id  = m.machine_id
        LEFT JOIN machine_scan scn ON scn.machine_id = m.machine_id
    )";

        public async Task<IEnumerable<MachineLineStatusDto>> GetMachineStatusDetailAsync(
            string? lineId = null,
            string? status = null)
        {
            var conditions = new List<string> { "1=1" };
            var parameters = new DynamicParameters();

            if (!string.IsNullOrEmpty(lineId))
            {
                var ids = lineId
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();

                if (ids.Count == 1)
                {
                    conditions.Add("LineId = :lineId");
                    parameters.Add("lineId", ids[0]);
                }
                else if (ids.Count > 1)
                {
                    // Dapper expands this into (:lineIds1, :lineIds2, ...)
                    conditions.Add("LineId IN :lineIds");
                    parameters.Add("lineIds", ids);
                }
            }

            if (!string.IsNullOrEmpty(status))
            {
                conditions.Add("Status = :status");
                parameters.Add("status", status);
            }

            var sql = MachineStatusCte + $@"
        SELECT MachineId, MachineTagNo, MachineModel, LineId, LineName,
               OperationId, OperationName, BrandName, MachineTypeName, Status
        FROM machine_status
        WHERE {string.Join(" AND ", conditions)}
        ORDER BY {LineOrderBy}, MachineTagNo";

            try
            {
                return await _db.QueryAsync<MachineLineStatusDto>(sql, parameters);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "GetMachineStatusDetailAsync failed. lineId={LineId}, status={Status}",
                    lineId, status);
                throw;
            }
        }

        public async Task<IEnumerable<LineMachineSummaryDto>> GetLineMachineSummaryAsync()
        {
            var sql = MachineStatusCte + $@"
        SELECT
            LineId,
            LineName,
            SUM(CASE WHEN Status = 'RUNNING'  THEN 1 ELSE 0 END) AS RunningCount,
            SUM(CASE WHEN Status = 'INACTIVE' THEN 1 ELSE 0 END) AS InactiveCount,
            SUM(CASE WHEN Status = 'CLOSED'   THEN 1 ELSE 0 END) AS ClosedCount,
            COUNT(*)                                             AS TotalCount
        FROM machine_status
        GROUP BY LineId, LineName
        ORDER BY {LineOrderBy}";

            try
            {
                return await _db.QueryAsync<LineMachineSummaryDto>(sql);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetLineMachineSummaryAsync failed.");
                throw;
            }
        }
    }
}