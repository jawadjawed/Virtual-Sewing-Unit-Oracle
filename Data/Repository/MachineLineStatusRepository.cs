
//using Dapper;
//using Microsoft.Extensions.Logging;
//using System;
//using System.Collections.Generic;
//using System.Data;
//using System.Threading.Tasks;
//using Virtual_Sweing_Unit_Web_Based.Data.Sap;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
//using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;

//namespace Virtual_Sweing_Unit_Web_Based.Repositories
//{
//    public class MachineLineStatusRepository : IMachineLineStatusRepository
//    {
//        private readonly SapHanaConnectionFactory _connectionFactory;
//        private readonly ILogger<MachineLineStatusRepository> _logger;

//        public MachineLineStatusRepository(
//            SapHanaConnectionFactory connectionFactory,
//            ILogger<MachineLineStatusRepository> logger)
//        {
//            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
//            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
//        }

//        //private const string MachineStatusCte = @"
//        //    WITH machine_op AS (
//        //        SELECT machine_id, MIN(operation_id) AS operation_id, MIN(operation_name) AS operation_name
//        //        FROM (
//        //            SELECT o.machine_id, o.operation_id, o.operation_name
//        //            FROM saphanadb.zpp_vs_operation o
//        //            WHERE o.machine_status = 'ASSIGNED'
//        //        ) t
//        //        GROUP BY machine_id
//        //    ),
//        //    machine_scan AS (
//        //        SELECT machine_id, MIN(scan_id) AS scan_id
//        //        FROM saphanadb.zpp_vs_emp_scnlg
//        //        WHERE scan_out_time IS NULL OR scan_out_time = 0
//        //        GROUP BY machine_id
//        //    ),
//        //    machine_status AS (
//        //        SELECT
//        //            m.machine_id                AS MachineId,
//        //            m.machine_tagno              AS MachineTagNo,
//        //            m.machine_model              AS MachineModel,
//        //            l.line_id                   AS LineId,
//        //            l.line_name                  AS LineName,
//        //            op.operation_id              AS OperationId,
//        //            op.operation_name            AS OperationName,
//        //            b.brand_name                 AS BrandName,
//        //            t.type_name                  AS MachineTypeName,
//        //            CASE
//        //                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NOT NULL THEN 'RUNNING'
//        //                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NULL     THEN 'CLOSED'
//        //                WHEN op.operation_id IS NULL     AND scn.scan_id IS NULL     THEN 'INACTIVE'
//        //                ELSE 'UNKNOWN'
//        //            END AS Status
//        //        FROM saphanadb.zpp_vs_machines m
//        //        INNER JOIN saphanadb.ZPP_VS_LINE l ON m.current_id = l.line_id
//        //        LEFT JOIN saphanadb.zpp_vs_machbrnd b ON m.brand_id = b.brand_id
//        //        LEFT JOIN saphanadb.zpp_vs_machtyp t ON m.type_id = t.type_id
//        //        LEFT JOIN machine_op   op  ON op.machine_id = m.machine_id
//        //        LEFT JOIN machine_scan scn ON scn.machine_id = m.machine_id
//        //    )";

//        private const string MachineStatusCte = @"
//    WITH machine_op AS (
//        SELECT machine_id, operation_id, operation_name
//        FROM (
//            SELECT
//                mm.MACHINE_ID   AS machine_id,
//                om.OP_M_ID      AS operation_id,
//                om.OP_NAME      AS operation_name,
//                ROW_NUMBER() OVER (
//                    PARTITION BY mm.MACHINE_ID
//                    ORDER BY mm.START_DATE DESC, mm.MLOM_ID DESC
//                ) AS rn
//            FROM saphanadb.ZPP_VS_MDLOPMACH mm
//            INNER JOIN saphanadb.ZPP_VS_MODL_OP_N mo
//                    ON mo.MDL_OP_ID = mm.MDL_OP_ID
//                   AND mo.IS_ACTIVE = 'YES'
//            INNER JOIN saphanadb.ZPP_VS_OP_MASTER om
//                    ON om.OP_M_ID = mo.OP_M_ID
//            WHERE mm.START_DATE <= TO_DECIMAL(TO_VARCHAR(CURRENT_UTCTIMESTAMP, 'YYYYMMDDHH24MISS'), 15, 0)
//              AND (mm.END_DATE IS NULL
//                   OR mm.END_DATE = 0
//                   OR mm.END_DATE > TO_DECIMAL(TO_VARCHAR(CURRENT_UTCTIMESTAMP, 'YYYYMMDDHH24MISS'), 15, 0))
//        ) t
//        WHERE rn = 1
//    ),
//    machine_scan AS (
//        SELECT machine_id, MIN(scan_id) AS scan_id
//        FROM saphanadb.zpp_vs_emp_scnlg
//        WHERE scan_out_time IS NULL OR scan_out_time = 0
//        GROUP BY machine_id
//    ),
//    machine_status AS (
//        -- unchanged from your current version
//        SELECT
//            m.machine_id    AS MachineId,
//            m.machine_tagno AS MachineTagNo,
//            m.machine_model AS MachineModel,
//            l.line_id       AS LineId,
//            l.line_name     AS LineName,
//            op.operation_id   AS OperationId,
//            op.operation_name AS OperationName,
//            b.brand_name    AS BrandName,
//            t.type_name     AS MachineTypeName,
//            CASE
//                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NOT NULL THEN 'RUNNING'
//                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NULL     THEN 'CLOSED'
//                WHEN op.operation_id IS NULL     AND scn.scan_id IS NULL     THEN 'INACTIVE'
//                ELSE 'UNKNOWN'
//            END AS Status
//        FROM saphanadb.zpp_vs_machines m
//        INNER JOIN saphanadb.ZPP_VS_LINE l ON m.current_id = l.line_id
//        LEFT JOIN saphanadb.zpp_vs_machbrnd b ON m.brand_id = b.brand_id
//        LEFT JOIN saphanadb.zpp_vs_machtyp  t ON m.type_id  = t.type_id
//        LEFT JOIN machine_op   op  ON op.machine_id  = m.machine_id
//        LEFT JOIN machine_scan scn ON scn.machine_id = m.machine_id
//    )";

//        //public async Task<IEnumerable<MachineLineStatusDto>> GetMachineStatusDetailAsync(string? lineId = null, string? status = null)
//        //{
//        //    //    var sql = MachineStatusCte + @"
//        //    //SELECT MachineId, MachineTagNo, MachineModel, LineId, LineName,
//        //    //       OperationId, OperationName, BrandName, MachineTypeName, Status
//        //    //FROM machine_status
//        //    //WHERE LineId = COALESCE(:lineId, LineId)
//        //    //  AND Status = COALESCE(:status, Status)
//        //    //ORDER BY LineName, MachineTagNo";

//        //    var sql = MachineStatusCte + @"
//        //SELECT MachineId, MachineTagNo, MachineModel, LineId, LineName,
//        //       OperationId, OperationName, BrandName, MachineTypeName, Status
//        //FROM machine_status
//        //WHERE LineId = COALESCE(:lineId, LineId)
//        //  AND Status = COALESCE(:status, Status)
//        //ORDER BY TO_INT(REPLACE(UPPER(LineName), 'LINE ', '')), MachineTagNo";

//        //    var parameters = new DynamicParameters();
//        //    parameters.Add("lineId", lineId, DbType.String, size: 50);
//        //    parameters.Add("status", status, DbType.String, size: 20);

//        //    try
//        //    {
//        //        return await _connectionFactory.WithConnectionAsync(conn =>
//        //            conn.QueryAsync<MachineLineStatusDto>(sql, parameters));
//        //    }
//        //    catch (Exception ex)
//        //    {
//        //        _logger.LogError(ex, "GetMachineStatusDetailAsync failed. lineId={LineId}, status={Status}", lineId, status);
//        //        throw;
//        //    }
//        //}

//        public async Task<IEnumerable<MachineLineStatusDto>> GetMachineStatusDetailAsync(string? lineId = null, string? status = null)
//        {
//            var conditions = new List<string> { "1=1" };
//            var parameters = new DynamicParameters();

//            if (!string.IsNullOrEmpty(lineId))
//            {
//                var ids = lineId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
//                if (ids.Count == 1)
//                {
//                    conditions.Add("LineId = :lineId");
//                    parameters.Add("lineId", ids[0]);
//                }
//                else if (ids.Count > 1)
//                {
//                    conditions.Add("LineId IN :lineIds");
//                    parameters.Add("lineIds", ids);
//                }
//            }

//            if (!string.IsNullOrEmpty(status))
//            {
//                conditions.Add("Status = :status");
//                parameters.Add("status", status);
//            }

//            var whereClause = string.Join(" AND ", conditions);

//            var sql = MachineStatusCte + $@"
//        SELECT MachineId, MachineTagNo, MachineModel, LineId, LineName,
//               OperationId, OperationName, BrandName, MachineTypeName, Status
//        FROM machine_status
//        WHERE {whereClause}
//        ORDER BY TO_INT(REPLACE(UPPER(LineName), 'LINE ', '')), MachineTagNo";

//            try
//            {
//                return await _connectionFactory.WithConnectionAsync(conn =>
//                    conn.QueryAsync<MachineLineStatusDto>(sql, parameters));
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "GetMachineStatusDetailAsync failed. lineId={LineId}, status={Status}", lineId, status);
//                throw;
//            }
//        }
//        public async Task<IEnumerable<LineMachineSummaryDto>> GetLineMachineSummaryAsync()
//        {
//            //var sql = MachineStatusCte + @"
//            //    SELECT
//            //        LineId,
//            //        LineName,
//            //        SUM(CASE WHEN Status = 'RUNNING'  THEN 1 ELSE 0 END) AS RunningCount,
//            //        SUM(CASE WHEN Status = 'INACTIVE' THEN 1 ELSE 0 END) AS InactiveCount,
//            //        SUM(CASE WHEN Status = 'CLOSED'   THEN 1 ELSE 0 END) AS ClosedCount,
//            //        COUNT(*)                                              AS TotalCount
//            //    FROM machine_status
//            //    GROUP BY LineId, LineName
//            //    ORDER BY LineName";
//            var sql = MachineStatusCte + @"
//                SELECT
//                    LineId,
//                    LineName,
//                    SUM(CASE WHEN Status = 'RUNNING'  THEN 1 ELSE 0 END) AS RunningCount,
//                    SUM(CASE WHEN Status = 'INACTIVE' THEN 1 ELSE 0 END) AS InactiveCount,
//                    SUM(CASE WHEN Status = 'CLOSED'   THEN 1 ELSE 0 END) AS ClosedCount,
//                    COUNT(*)                                              AS TotalCount
//                FROM machine_status
//                GROUP BY LineId, LineName
//                  ORDER BY TO_INT(REPLACE(UPPER(LineName), 'LINE ', ''))";

//            return await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryAsync<LineMachineSummaryDto>(sql));
//        }
//    }
//}



using Dapper;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public class MachineLineStatusRepository : IMachineLineStatusRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<MachineLineStatusRepository> _logger;

        public MachineLineStatusRepository(
            SapHanaConnectionFactory connectionFactory,
            ILogger<MachineLineStatusRepository> logger)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        //private const string MachineStatusCte = @"
        //    WITH machine_op AS (
        //        SELECT machine_id, MIN(operation_id) AS operation_id, MIN(operation_name) AS operation_name
        //        FROM (
        //            SELECT o.machine_id, o.operation_id, o.operation_name
        //            FROM saphanadb.zpp_vs_operation o
        //            WHERE o.machine_status = 'ASSIGNED'
        //        ) t
        //        GROUP BY machine_id
        //    ),
        //    machine_scan AS (
        //        SELECT machine_id, MIN(scan_id) AS scan_id
        //        FROM saphanadb.zpp_vs_emp_scnlg
        //        WHERE scan_out_time IS NULL OR scan_out_time = 0
        //        GROUP BY machine_id
        //    ),
        //    machine_status AS (
        //        SELECT
        //            m.machine_id                AS MachineId,
        //            m.machine_tagno              AS MachineTagNo,
        //            m.machine_model              AS MachineModel,
        //            l.line_id                   AS LineId,
        //            l.line_name                  AS LineName,
        //            op.operation_id              AS OperationId,
        //            op.operation_name            AS OperationName,
        //            b.brand_name                 AS BrandName,
        //            t.type_name                  AS MachineTypeName,
        //            CASE
        //                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NOT NULL THEN 'RUNNING'
        //                WHEN op.operation_id IS NOT NULL AND scn.scan_id IS NULL     THEN 'CLOSED'
        //                WHEN op.operation_id IS NULL     AND scn.scan_id IS NULL     THEN 'INACTIVE'
        //                ELSE 'UNKNOWN'
        //            END AS Status
        //        FROM saphanadb.zpp_vs_machines m
        //        INNER JOIN saphanadb.ZPP_VS_LINE l ON m.current_id = l.line_id
        //        LEFT JOIN saphanadb.zpp_vs_machbrnd b ON m.brand_id = b.brand_id
        //        LEFT JOIN saphanadb.zpp_vs_machtyp t ON m.type_id = t.type_id
        //        LEFT JOIN machine_op   op  ON op.machine_id = m.machine_id
        //        LEFT JOIN machine_scan scn ON scn.machine_id = m.machine_id
        //    )";

        private const string MachineStatusCte = @"
    WITH machine_op AS (
        SELECT machine_id, operation_id, operation_name
        FROM (
            SELECT
                x.machine_id    AS machine_id,
                o.op_m_id       AS operation_id,
                o.op_name       AS operation_name,
                ROW_NUMBER() OVER (
                    PARTITION BY x.machine_id
                    ORDER BY x.start_date DESC, x.mlom_id DESC
                ) AS rn
            FROM saphanadb.zpp_vs_mdlopmach x
            INNER JOIN saphanadb.zpp_vs_machines mc
                    ON mc.machine_id = x.machine_id
            INNER JOIN saphanadb.zpp_vs_model_asg a
                    ON a.assignment_id = x.asg_id
                   AND a.is_active = 1
                   AND a.line_id = mc.current_id
            INNER JOIN saphanadb.zpp_vs_modl_op_n mo
                    ON mo.mdl_op_id = x.mdl_op_id
                   AND TRIM(mo.is_active) = '1'
            INNER JOIN saphanadb.zpp_vs_op_master o
                    ON o.op_m_id = mo.op_m_id
            WHERE x.end_date IS NULL
               OR x.end_date = 0
               OR x.end_date > TO_BIGINT(TO_VARCHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS'))
        ) t
        WHERE rn = 1
    ),
    machine_scan AS (
        SELECT machine_id, MIN(scan_id) AS scan_id
        FROM saphanadb.zpp_vs_emp_scnlg
        WHERE scan_out_time IS NULL OR scan_out_time = 0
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
        FROM saphanadb.zpp_vs_machines m
        INNER JOIN saphanadb.ZPP_VS_LINE l ON m.current_id = l.line_id
        LEFT JOIN saphanadb.zpp_vs_machbrnd b ON m.brand_id = b.brand_id
        LEFT JOIN saphanadb.zpp_vs_machtyp  t ON m.type_id  = t.type_id
        LEFT JOIN machine_op   op  ON op.machine_id  = m.machine_id
        LEFT JOIN machine_scan scn ON scn.machine_id = m.machine_id
    )";

        //public async Task<IEnumerable<MachineLineStatusDto>> GetMachineStatusDetailAsync(string? lineId = null, string? status = null)
        //{
        //    //    var sql = MachineStatusCte + @"
        //    //SELECT MachineId, MachineTagNo, MachineModel, LineId, LineName,
        //    //       OperationId, OperationName, BrandName, MachineTypeName, Status
        //    //FROM machine_status
        //    //WHERE LineId = COALESCE(:lineId, LineId)
        //    //  AND Status = COALESCE(:status, Status)
        //    //ORDER BY LineName, MachineTagNo";

        //    var sql = MachineStatusCte + @"
        //SELECT MachineId, MachineTagNo, MachineModel, LineId, LineName,
        //       OperationId, OperationName, BrandName, MachineTypeName, Status
        //FROM machine_status
        //WHERE LineId = COALESCE(:lineId, LineId)
        //  AND Status = COALESCE(:status, Status)
        //ORDER BY TO_INT(REPLACE(UPPER(LineName), 'LINE ', '')), MachineTagNo";

        //    var parameters = new DynamicParameters();
        //    parameters.Add("lineId", lineId, DbType.String, size: 50);
        //    parameters.Add("status", status, DbType.String, size: 20);

        //    try
        //    {
        //        return await _connectionFactory.WithConnectionAsync(conn =>
        //            conn.QueryAsync<MachineLineStatusDto>(sql, parameters));
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "GetMachineStatusDetailAsync failed. lineId={LineId}, status={Status}", lineId, status);
        //        throw;
        //    }
        //}

        public async Task<IEnumerable<MachineLineStatusDto>> GetMachineStatusDetailAsync(string? lineId = null, string? status = null)
        {
            var conditions = new List<string> { "1=1" };
            var parameters = new DynamicParameters();

            if (!string.IsNullOrEmpty(lineId))
            {
                var ids = lineId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                if (ids.Count == 1)
                {
                    conditions.Add("LineId = :lineId");
                    parameters.Add("lineId", ids[0]);
                }
                else if (ids.Count > 1)
                {
                    conditions.Add("LineId IN :lineIds");
                    parameters.Add("lineIds", ids);
                }
            }

            if (!string.IsNullOrEmpty(status))
            {
                conditions.Add("Status = :status");
                parameters.Add("status", status);
            }

            var whereClause = string.Join(" AND ", conditions);

            var sql = MachineStatusCte + $@"
        SELECT MachineId, MachineTagNo, MachineModel, LineId, LineName,
               OperationId, OperationName, BrandName, MachineTypeName, Status
        FROM machine_status
        WHERE {whereClause}
        ORDER BY TO_INT(REPLACE(UPPER(LineName), 'LINE ', '')), MachineTagNo";

            try
            {
                return await _connectionFactory.WithConnectionAsync(conn =>
                    conn.QueryAsync<MachineLineStatusDto>(sql, parameters));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetMachineStatusDetailAsync failed. lineId={LineId}, status={Status}", lineId, status);
                throw;
            }
        }
        public async Task<IEnumerable<LineMachineSummaryDto>> GetLineMachineSummaryAsync()
        {
            //var sql = MachineStatusCte + @"
            //    SELECT
            //        LineId,
            //        LineName,
            //        SUM(CASE WHEN Status = 'RUNNING'  THEN 1 ELSE 0 END) AS RunningCount,
            //        SUM(CASE WHEN Status = 'INACTIVE' THEN 1 ELSE 0 END) AS InactiveCount,
            //        SUM(CASE WHEN Status = 'CLOSED'   THEN 1 ELSE 0 END) AS ClosedCount,
            //        COUNT(*)                                              AS TotalCount
            //    FROM machine_status
            //    GROUP BY LineId, LineName
            //    ORDER BY LineName";
            var sql = MachineStatusCte + @"
                SELECT
                    LineId,
                    LineName,
                    SUM(CASE WHEN Status = 'RUNNING'  THEN 1 ELSE 0 END) AS RunningCount,
                    SUM(CASE WHEN Status = 'INACTIVE' THEN 1 ELSE 0 END) AS InactiveCount,
                    SUM(CASE WHEN Status = 'CLOSED'   THEN 1 ELSE 0 END) AS ClosedCount,
                    COUNT(*)                                              AS TotalCount
                FROM machine_status
                GROUP BY LineId, LineName
                  ORDER BY TO_INT(REPLACE(UPPER(LineName), 'LINE ', ''))";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<LineMachineSummaryDto>(sql));
        }
    }
}
