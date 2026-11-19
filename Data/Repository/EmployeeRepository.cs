


//using Dapper;
//using Microsoft.Extensions.Logging;
//using System;
//using System.Collections.Generic;
//using System.Data;
//using System.Data.Common;
//using System.Globalization;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using Virtual_Sweing_Unit_Web_Based.Data.Sap;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;
//using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
//using Virtual_Sweing_Unit_Web_Based.Services;

//namespace Virtual_Sweing_Unit_Web_Based.Repositories
//{

//    public class EmployeeRepository : IEmployeeRepository
//    {
//        private readonly SapHanaConnectionFactory _connectionFactory;
//        private readonly ILogger<EmployeeRepository> _logger;
//        private readonly IIdGeneratorService _idGenerator;

//        public EmployeeRepository(
//            SapHanaConnectionFactory connectionFactory,
//            ILogger<EmployeeRepository> logger,
//            IIdGeneratorService idGenerator)
//        {
//            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
//            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
//            _idGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
//        }

//        private static string FormatDateForHana(DateTime? date) =>
//            (date ?? DateTime.UtcNow).ToString("yyyy-MM-dd HH:mm:ss");

//        private static string FormatDateOnlyForHana(DateTime? date) =>
//            (date ?? DateTime.UtcNow).ToString("yyyy-MM-dd");


//        private const string MachineMappingSql = @"
//            SELECT
//                TRIM(o.op_m_id)                                      AS OperationId,
//                o.op_name                                            AS OperationName,
//                CAST(COALESCE(mo.op_sam, o.op_sam) AS NVARCHAR(30))  AS OperationSam,
//                a.model_master_id                                    AS ModelMasterId,
//                mm.model_description                                 AS ModelDescription
//            FROM saphanadb.zpp_vs_mdlopmach x
//            JOIN saphanadb.zpp_vs_machines m     ON m.machine_id = x.machine_id
//            JOIN saphanadb.zpp_vs_model_asg a    ON a.assignment_id = x.asg_id
//                                                AND a.is_active = 1
//                                                AND a.line_id = m.current_id
//            JOIN saphanadb.zpp_vs_modl_op_n mo      ON mo.mdl_op_id = x.mdl_op_id
//                                                AND TRIM(mo.is_active) = '1'
//            JOIN saphanadb.zpp_vs_op_master o    ON o.op_m_id = mo.op_m_id
//            LEFT JOIN saphanadb.zpp_vs_model mm  ON mm.model_master_id = a.model_master_id
//            WHERE x.machine_id = :machineId
//              AND (x.end_date IS NULL OR x.end_date = 0 OR x.end_date > TO_BIGINT(TO_VARCHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')))
//            LIMIT 1";

//        private const string OperationJoinSql = @"
//            LEFT JOIN saphanadb.zpp_vs_operation oo
//                   ON TRIM(oo.operation_id) = TRIM(CAST(s.operation_id AS NVARCHAR(50)))
//                  AND TRIM(oo.machine_id)   = TRIM(CAST(s.machine_id   AS NVARCHAR(50)))
//            LEFT JOIN saphanadb.zpp_vs_op_master o
//                   ON TRIM(o.op_m_id) = TRIM(CAST(s.operation_id AS NVARCHAR(50)))";

//        private const string OperationNameExpr = "COALESCE(oo.operation_name, o.op_name)";
//        private const string OperationSamExpr = "CAST(COALESCE(oo.operation_sam, o.op_sam) AS NVARCHAR(30))";

//        // Common FROM + JOINs for every "scan with full display details" query.
//        private const string ScanDetailFromSql = @"
//            FROM saphanadb.zpp_vs_emp_scnlg s
//            LEFT JOIN saphanadb.zpp_emplist e        ON s.emp_id = e.empno
//            LEFT JOIN saphanadb.zpp_vs_machines m    ON s.machine_id = m.machine_id"
//            + OperationJoinSql + @"
//            LEFT JOIN saphanadb.zpp_vs_model modl    ON s.model_master_id = modl.model_master_id
//            LEFT JOIN saphanadb.ZPP_VS_LINE l        ON m.current_id = l.line_id";

//        // =====================================================================
//        // EMPLOYEE METHODS
//        // =====================================================================

//        public async Task<string?> GetMachineIdByTagNoAsync(string machineTagNo)
//        {
//            const string sql = @"
//                SELECT machine_id 
//                FROM saphanadb.zpp_vs_machines 
//                WHERE machine_tagno = :tagNo
//                ORDER BY machine_id
//                LIMIT 1";

//            return await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryFirstOrDefaultAsync<string>(sql, new { tagNo = machineTagNo }));
//        }

//        public async Task<EmployeeDto> GetByIdAsync(string empId)
//        {
//            const string sql = @"
//                SELECT 
//                    empno AS EmpId, 
//                    empname AS EmpName
//                FROM saphanadb.zpp_emplist
//                WHERE empno = :empId";

//            return await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryFirstOrDefaultAsync<EmployeeDto>(sql, new { EmpId = empId }));
//        }

//        public async Task<IEnumerable<EmployeeDto>> GetAllAsync()
//        {
//            const string sql = @"
//                SELECT 
//                    empno AS EmpId, 
//                    empname AS EmpName
//                FROM saphanadb.zpp_emplist
//                ORDER BY empname";

//            return await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryAsync<EmployeeDto>(sql));
//        }

//        public async Task<IEnumerable<EmployeeDto>> SearchAsync(string searchTerm)
//        {
//            const string sql = @"
//                SELECT 
//                    empno AS EmpId, 
//                    empname AS EmpName
//                FROM saphanadb.zpp_emplist
//                WHERE UPPER(empno) LIKE UPPER(:search) OR UPPER(empname) LIKE UPPER(:search)
//                ORDER BY empname";

//            return await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryAsync<EmployeeDto>(sql, new { search = $"%{searchTerm}%" }));
//        }

//        public async Task<IEnumerable<EmployeeScanDto>> GetAllScanHistoryAsync(DateTime? fromDate, DateTime? toDate)
//        {
//            const string baseSql = @"
//            SELECT 
//                s.scan_id           AS ScanId,
//                s.emp_id            AS EmpId,
//                e.empname           AS EmpName,
//                s.machine_id        AS MachineId,
//                m.machine_tagno     AS MachineTagNo,
//                m.machine_model     AS MachineModel,
//                s.operation_id      AS OperationId,
//                " + OperationNameExpr + @" AS OperationName,
//                " + OperationSamExpr + @"  AS OperationSam,
//                s.model_master_id   AS ModelId,
//                modl.model_description AS ModelDescription,
//                m.current_id        AS LineId,           
//                l.line_name         AS LineName,
//                CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTimeStr,
//                CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
//                CASE 
//                    WHEN s.scan_out_time IS NULL OR s.scan_out_time = 0 THEN 
//                        CAST(FLOOR(SECONDS_BETWEEN(
//                            TO_TIMESTAMP(s.scan_in_time, 'YYYYMMDDHH24MISS'), 
//                            CURRENT_TIMESTAMP
//                        ) / 60) AS INTEGER)
//                    ELSE 
//                        CAST(FLOOR(SECONDS_BETWEEN(
//                            TO_TIMESTAMP(s.scan_in_time, 'YYYYMMDDHH24MISS'),
//                            TO_TIMESTAMP(s.scan_out_time, 'YYYYMMDDHH24MISS')
//                        ) / 60) AS INTEGER)
//                END AS DurationMinutes,
//                CASE 
//                    WHEN s.scan_out_time IS NULL OR s.scan_out_time = 0 THEN 'ACTIVE'
//                    ELSE 'COMPLETED'
//                END AS ScanStatus"
//                + ScanDetailFromSql + @"
//            WHERE 1=1";

//            var sqlBuilder = new StringBuilder(baseSql);
//            var parameters = new DynamicParameters();

//            if (fromDate.HasValue)
//            {
//                long fromNum = long.Parse(fromDate.Value.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
//                sqlBuilder.AppendLine(" AND s.scan_in_time >= :fromDate");
//                parameters.Add("fromDate", fromNum);
//            }

//            if (toDate.HasValue)
//            {
//                var endOfDay = toDate.Value.Date.AddDays(1).AddTicks(-1);
//                long toNum = long.Parse(endOfDay.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
//                sqlBuilder.AppendLine(" AND s.scan_in_time <= :toDate");
//                parameters.Add("toDate", toNum);
//            }

//            sqlBuilder.AppendLine(" ORDER BY s.scan_in_time DESC");

//            var flatResults = await _connectionFactory.WithConnectionAsync(async conn =>
//                await conn.QueryAsync<EmployeeScanFlatDto>(sqlBuilder.ToString(), parameters));

//            return flatResults.Select(MapToEmployeeScanDto);
//        }

//        private class EmployeeScanFlatDto
//        {
//            public string ScanId { get; set; }
//            public string EmpId { get; set; }
//            public string EmpName { get; set; }
//            public string MachineId { get; set; }
//            public string MachineTagNo { get; set; }
//            public string MachineModel { get; set; }
//            public string OperationId { get; set; }
//            public string OperationName { get; set; }
//            public string OperationSam { get; set; }
//            public string ModelId { get; set; }
//            public string ModelDescription { get; set; }
//            public string LineId { get; set; }
//            public string LineName { get; set; }
//            public string ScanInTimeStr { get; set; }
//            public string ScanOutTimeStr { get; set; }
//            public string? DurationMinutes { get; set; }
//            public string ScanStatus { get; set; }
//        }


//        private static EmployeeScanDto MapToEmployeeScanDto(EmployeeScanFlatDto f)
//        {
//            var scanIn = ParseSapTimestamp(f.ScanInTimeStr);
//            var scanOut = ParseSapTimestamp(f.ScanOutTimeStr);

//            return new EmployeeScanDto
//            {
//                ScanId = long.TryParse(f.ScanId, out var sid) ? sid : 0,
//                EmpId = f.EmpId,
//                EmpName = f.EmpName,
//                MachineId = SafeParseInt(f.MachineId),
//                MachineTagNo = f.MachineTagNo,
//                MachineModel = f.MachineModel,
//                OperationId = SafeParseInt(f.OperationId),
//                OperationName = f.OperationName,
//                OperationSam = SafeParseDecimal(f.OperationSam),
//                ModelId = SafeParseInt(f.ModelId),
//                ModelDescription = f.ModelDescription,
//                LineId = SafeParseInt(f.LineId),
//                LineName = f.LineName,
//                ScanInTime = scanIn,
//                ScanOutTime = scanOut,
//                ScanStatus = f.ScanStatus ?? (scanIn.HasValue && !scanOut.HasValue ? "ACTIVE" : "COMPLETED"),
//                DurationMinutes = SafeParseDuration(f.DurationMinutes)
//            };
//        }

//        private static int? SafeParseInt(string val) =>
//            int.TryParse(val?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var res) ? res : null;

//        private static decimal? SafeParseDecimal(string val) =>
//            decimal.TryParse(val?.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var res) ? res : null;

//        private static DateTime? ParseSapTimestamp(string val)
//        {
//            if (string.IsNullOrWhiteSpace(val) || val == "0") return null;

//            return DateTime.TryParseExact(val, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
//                ? dt
//                : null;
//        }

//        // =====================================================================
//        // SCAN IN — single connection, single transaction, no post-commit re-read
//        // (live logic: NEW assignment tables only)
//        // =====================================================================
//        public async Task<EmployeeScanDto> CreateScanAsync(string empId, string machineTagNo)
//        {
//            return await _connectionFactory.WithConnectionAsync(async conn =>
//            {
//                using var trans = await conn.BeginTransactionAsync();
//                try
//                {
//                    // NOTE: employee existence is already validated by the service layer
//                    // (EmployeeService.ProcessScanInAsync calls GetByIdAsync first).

//                    // Get machine ID, its current line, tag, and model in one go
//                    const string machineSql = @"
//                        SELECT 
//                            machine_id     AS MachineId, 
//                            current_id     AS CurrentId, 
//                            machine_tagno  AS MachineTagNo, 
//                            machine_model  AS MachineModel
//                        FROM saphanadb.zpp_vs_machines 
//                        WHERE UPPER(TRIM(machine_tagno)) = UPPER(TRIM(:tagNo))
//                        ORDER BY machine_id
//                        LIMIT 1";
//                    var machine = await conn.QueryFirstOrDefaultAsync<MachineLookupDto>(
//                        machineSql, new { tagNo = machineTagNo }, trans);

//                    if (machine == null || string.IsNullOrEmpty(machine.MachineId))
//                        throw new InvalidOperationException($"Machine not found with tag: {machineTagNo}");

//                    var machineId = machine.MachineId;
//                    var lineId = machine.CurrentId;
//                    await EnsureMachineAssignedToLineAsync(conn, trans, machineTagNo, lineId);

//                    // Check machine not already in use
//                    const string activeCheckSql = @"
//                        SELECT COUNT(*) 
//                        FROM saphanadb.zpp_vs_emp_scnlg 
//                        WHERE machine_id = :machineId 
//                        AND (scan_out_time IS NULL OR scan_out_time = 0)";
//                    var activeCount = await conn.ExecuteScalarAsync<int>(activeCheckSql, new { machineId }, trans);
//                    if (activeCount > 0)
//                        throw new InvalidOperationException(
//                            $"Machine {machineTagNo} is already in use. Please complete the current scan first.");

//                    // The operation + model this machine is assigned to (new assignment tables)
//                    var mapping = await conn.QueryFirstOrDefaultAsync<OperationMappingDto>(
//                        MachineMappingSql, new { machineId }, trans);

//                    if (mapping == null || string.IsNullOrEmpty(mapping.OperationId))
//                        throw new InvalidOperationException($"No operation configured for machine: {machineId}");

//                    // Line name and employee name for the response DTO (cheap, same connection)
//                    string? lineName = null;
//                    if (!string.IsNullOrWhiteSpace(lineId) && lineId != "0")
//                    {
//                        const string lineNameSql = "SELECT line_name FROM saphanadb.ZPP_VS_LINE WHERE line_id = :lineId";
//                        lineName = await conn.ExecuteScalarAsync<string>(lineNameSql, new { lineId }, trans);
//                    }

//                    const string empNameSql = "SELECT empname FROM saphanadb.zpp_emplist WHERE empno = :empId";
//                    var empName = await conn.ExecuteScalarAsync<string>(empNameSql, new { empId }, trans);

//                    // Generate ID (in-memory, essentially free — see IIdGeneratorService)
//                    var newScanId = await _idGenerator.GetNextIdAsync("zpp_vs_emp_scnlg", "scan_id", _connectionFactory);
//                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");

//                    const string insertSql = @"
//                        INSERT INTO saphanadb.zpp_vs_emp_scnlg 
//                            (scan_id, emp_id, machine_id, operation_id, model_master_id, line_id, 
//                             scan_in_time, created_at)
//                        VALUES 
//                            (:scanId, :empId, :machineId, :operationId, :modelId, :lineId, 
//                             :scanInTime, :createdAt)";

//                    await conn.ExecuteAsync(insertSql, new
//                    {
//                        scanId = newScanId,
//                        empId,
//                        machineId,
//                        operationId = mapping.OperationId,
//                        modelId = mapping.ModelMasterId ?? "",
//                        lineId = lineId ?? "",
//                        scanInTime = now,
//                        createdAt = now
//                    }, trans);

//                    await trans.CommitAsync();

//                    // Build the return DTO from data already in hand — no re-read needed.
//                    return new EmployeeScanDto
//                    {
//                        ScanId = long.Parse(newScanId),
//                        EmpId = empId,
//                        EmpName = empName,
//                        MachineId = SafeParseInt(machineId),
//                        MachineTagNo = machine.MachineTagNo,
//                        MachineModel = machine.MachineModel,
//                        OperationId = SafeParseInt(mapping.OperationId),
//                        OperationName = mapping.OperationName,
//                        OperationSam = SafeParseDecimal(mapping.OperationSam),
//                        ModelId = SafeParseInt(mapping.ModelMasterId),
//                        ModelDescription = mapping.ModelDescription,
//                        LineId = SafeParseInt(lineId),
//                        LineName = lineName,
//                        ScanInTime = ParseSapTimestamp(now),
//                        ScanOutTime = null,
//                        ScanStatus = "ACTIVE",
//                        DurationMinutes = null
//                    };
//                }
//                catch
//                {
//                    await trans.RollbackAsync();
//                    throw;
//                }
//            });
//        }

//        private class MachineLookupDto
//        {
//            public string MachineId { get; set; }
//            public string CurrentId { get; set; }
//            public string MachineTagNo { get; set; }
//            public string MachineModel { get; set; }
//        }

//        private class OperationMappingDto
//        {
//            public string OperationId { get; set; }
//            public string OperationName { get; set; }
//            public string OperationSam { get; set; }
//            public string ModelMasterId { get; set; }
//            public string ModelDescription { get; set; }
//        }


//        public async Task<int> TransferActiveScansForMachineAsync(string machineId, string? newOperationId)
//        {
//            if (string.IsNullOrWhiteSpace(machineId)) return 0;

//            return await _connectionFactory.WithConnectionAsync(async conn =>
//            {
//                using var trans = await conn.BeginTransactionAsync();
//                try
//                {
//                    // 1. Find all currently-open scans on this machine
//                    const string activeScansSql = @"
//                        SELECT scan_id, emp_id, scan_in_time
//                        FROM saphanadb.zpp_vs_emp_scnlg
//                        WHERE machine_id = :machineId
//                          AND (scan_out_time IS NULL OR scan_out_time = 0)";

//                    var activeScans = (await conn.QueryAsync<(string ScanId, string EmpId, string ScanInTime)>(
//                        activeScansSql, new { machineId }, trans)).ToList();

//                    if (activeScans.Count == 0)
//                    {
//                        await trans.CommitAsync();
//                        return 0;
//                    }

//                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");

//                    // 2. Close every open scan on this machine
//                    const string closeSql = @"
//                        UPDATE saphanadb.zpp_vs_emp_scnlg
//                        SET scan_out_time = :now,
//                            duration = :duration
//                        WHERE scan_id = :scanId";

//                    foreach (var scan in activeScans)
//                    {
//                        var duration = CalculateDurationMinutes(scan.ScanInTime, now);
//                        await conn.ExecuteAsync(closeSql, new
//                        {
//                            now,
//                            duration = (object?)duration ?? DBNull.Value,
//                            scanId = scan.ScanId
//                        }, trans);
//                    }

//                    // 3. Re-open a fresh scan for each affected employee under the machine's CURRENT assignment
//                    if (!string.IsNullOrWhiteSpace(newOperationId))
//                    {
//                        var mapping = await conn.QueryFirstOrDefaultAsync<OperationMappingDto>(
//                            MachineMappingSql, new { machineId }, trans);

//                        if (mapping == null || string.IsNullOrEmpty(mapping.OperationId))
//                        {
//                            _logger.LogWarning(
//                                "Machine {MachineId} has no active operation assignment; {Count} scan(s) were closed but not re-opened",
//                                machineId, activeScans.Count);
//                        }
//                        else
//                        {
//                            const string lineSql = @"
//                                SELECT current_id FROM saphanadb.zpp_vs_machines WHERE machine_id = :machineId";
//                            var lineId = await conn.ExecuteScalarAsync<string>(
//                                lineSql, new { machineId }, trans);

//                            foreach (var scan in activeScans)
//                            {
//                                var newScanId = await _idGenerator.GetNextIdAsync("zpp_vs_emp_scnlg", "scan_id", _connectionFactory);

//                                const string insertSql = @"
//                                    INSERT INTO saphanadb.zpp_vs_emp_scnlg
//                                        (scan_id, emp_id, machine_id, operation_id, model_master_id, line_id,
//                                         scan_in_time, created_at)
//                                    VALUES
//                                        (:scanId, :empId, :machineId, :operationId, :modelId, :lineId,
//                                         :scanInTime, :createdAt)";

//                                await conn.ExecuteAsync(insertSql, new
//                                {
//                                    scanId = newScanId,
//                                    empId = scan.EmpId,
//                                    machineId,
//                                    operationId = mapping.OperationId,
//                                    modelId = mapping.ModelMasterId ?? "",
//                                    lineId = lineId ?? "",
//                                    scanInTime = now,
//                                    createdAt = now
//                                }, trans);
//                            }
//                        }
//                    }

//                    await trans.CommitAsync();
//                    _logger.LogInformation(
//                        "Transferred {Count} active scan(s) on machine {MachineId} (re-open requested: {Reopen})",
//                        activeScans.Count, machineId, !string.IsNullOrWhiteSpace(newOperationId));

//                    return activeScans.Count;
//                }
//                catch
//                {
//                    await trans.RollbackAsync();
//                    throw;
//                }
//            });
//        }

//        // =====================================================================
//        // SCAN OUT (by tag) — single connection, no post-commit re-read
//        // =====================================================================
//        public async Task<EmployeeScanDto> CompleteScanByTagNoAsync(string empId, string machineTagNo)
//        {
//            return await _connectionFactory.WithConnectionAsync(async conn =>
//            {
//                using var trans = await conn.BeginTransactionAsync();
//                try
//                {
//                    // 1. Get machine ID
//                    var machineId = await conn.QueryFirstOrDefaultAsync<string>(
//                        @"SELECT machine_id 
//                          FROM saphanadb.zpp_vs_machines 
//                          WHERE machine_tagno = :tagNo
//                          ORDER BY machine_id
//                          LIMIT 1",
//                        new { tagNo = machineTagNo }, trans);

//                    if (string.IsNullOrEmpty(machineId))
//                        throw new InvalidOperationException($"Machine not found: {machineTagNo}");

//                    // 2. Get the active scan with all display fields needed for the response
//                    var flat = await conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(
//                        ActiveScanDetailSql,
//                        new { empId, machineId }, trans);

//                    if (flat == null)
//                        throw new InvalidOperationException("No active scan found");

//                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");
//                    var durationMinutes = CalculateDurationMinutes(flat.ScanInTimeStr, now);

//                    // 3. Update scan
//                    var rows = await conn.ExecuteAsync(
//                        @"UPDATE saphanadb.zpp_vs_emp_scnlg
//                          SET scan_out_time = :scanOutTime,
//                              duration = :duration
//                          WHERE scan_id = :scanId
//                            AND (scan_out_time IS NULL OR scan_out_time = 0)",
//                        new
//                        {
//                            scanOutTime = now,
//                            duration = (object?)durationMinutes ?? DBNull.Value,
//                            scanId = flat.ScanId
//                        },
//                        trans);

//                    if (rows == 0)
//                        throw new InvalidOperationException("Scan already completed or not found");

//                    await trans.CommitAsync();

//                    flat.ScanOutTimeStr = now;
//                    flat.DurationMinutes = durationMinutes?.ToString();
//                    flat.ScanStatus = "COMPLETED";

//                    return MapToEmployeeScanDto(flat);
//                }
//                catch
//                {
//                    await trans.RollbackAsync();
//                    throw;
//                }
//            });
//        }

//        public async Task<EmployeeScanDto> GetScanByIdAsync(string scanId)
//        {
//            const string sql = @"
//                SELECT 
//                    s.scan_id               AS ScanId,
//                    s.emp_id                AS EmpId,
//                    e.empname               AS EmpName,
//                    s.machine_id            AS MachineId,
//                    m.machine_tagno         AS MachineTagNo,
//                    m.machine_model         AS MachineModel,
//                    s.operation_id          AS OperationId,
//                    " + OperationNameExpr + @" AS OperationName,
//                    " + OperationSamExpr + @"  AS OperationSam,
//                    s.model_master_id       AS ModelId,
//                    modl.model_description  AS ModelDescription,
//                    m.current_id            AS LineId,
//                    l.line_name             AS LineName,
//                    CAST(s.scan_in_time  AS NVARCHAR(14)) AS ScanInTimeStr,
//                    CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
//                    CAST(s.duration AS NVARCHAR(20)) AS DurationMinutes,
//                    CASE WHEN s.scan_out_time IS NULL OR s.scan_out_time = 0 
//                         THEN 'ACTIVE' ELSE 'COMPLETED' END AS ScanStatus"
//                + ScanDetailFromSql + @"
//                WHERE s.scan_id = :scanId";

//            var flat = await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(sql, new { scanId }));

//            return flat == null ? null : MapToEmployeeScanDto(flat);
//        }

//        public async Task<IEnumerable<ActiveScanDto>> GetAllActiveScansAsync()
//        {
//            // An active scan is shown only while the machine still has an ACTIVE assignment on its current line
//            // for an ACTIVE model. Active scans are live data, so the NEW tables only are used here.
//            const string sql = @"
//                SELECT 
//                    s.scan_id,
//                    s.emp_id,
//                    e.empname AS EmpName,
//                    m.machine_tagno AS MachineTagNo,
//                    o.op_name AS OperationName,
//                    modl.model_description AS ModelDescription,
//                    s.line_id,
//                    CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTime,   
//                    TO_DECIMAL(SECONDS_BETWEEN(
//                        TO_TIMESTAMP(s.scan_in_time, 'YYYYMMDDHH24MISS'),
//                        CURRENT_TIMESTAMP
//                    ) / 60.0, 10, 2) AS DurationMinutes
//                FROM saphanadb.zpp_vs_emp_scnlg s
//                JOIN saphanadb.zpp_emplist e            ON s.emp_id = e.empno
//                JOIN saphanadb.zpp_vs_machines m        ON s.machine_id = m.machine_id
//                JOIN saphanadb.ZPP_VS_LINE l            ON l.line_id = m.current_id        
//                JOIN saphanadb.zpp_vs_mdlopmach x       ON x.machine_id = m.machine_id
//                                                       AND (x.end_date IS NULL OR x.end_date = 0 OR x.end_date > TO_BIGINT(TO_VARCHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')))
//                JOIN saphanadb.zpp_vs_model_asg a       ON a.assignment_id = x.asg_id
//                                                       AND a.is_active = 1
//                                                       AND a.line_id = m.current_id
//                JOIN saphanadb.zpp_vs_modl_op_n mo      ON mo.mdl_op_id = x.mdl_op_id
//                                                       AND TRIM(mo.is_active) = '1'
//                JOIN saphanadb.zpp_vs_op_master o       ON o.op_m_id = mo.op_m_id
//                JOIN saphanadb.zpp_vs_model modl        ON modl.model_master_id = a.model_master_id
//                                                       AND modl.is_active = '1'          
//                WHERE s.scan_out_time IS NULL OR s.scan_out_time = 0
//                ORDER BY s.scan_in_time DESC";

//            return await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryAsync<ActiveScanDto>(sql));
//        }

//        // =====================================================================
//        // COMPLETE SCAN BY ID — single connection, no post-commit re-read
//        // =====================================================================
//        public async Task<EmployeeScanDto> CompleteScanAsync(string scanId)
//        {
//            return await _connectionFactory.WithConnectionAsync(async conn =>
//            {
//                using var trans = await conn.BeginTransactionAsync();
//                try
//                {
//                    const string getSql = @"
//                        SELECT 
//                            s.scan_id               AS ScanId,
//                            s.emp_id                AS EmpId,
//                            e.empname               AS EmpName,
//                            s.machine_id            AS MachineId,
//                            m.machine_tagno         AS MachineTagNo,
//                            m.machine_model         AS MachineModel,
//                            s.operation_id          AS OperationId,
//                            " + OperationNameExpr + @" AS OperationName,
//                            " + OperationSamExpr + @"  AS OperationSam,
//                            s.model_master_id       AS ModelId,
//                            modl.model_description  AS ModelDescription,
//                            m.current_id            AS LineId,
//                            l.line_name             AS LineName,
//                            CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTimeStr"
//                        + ScanDetailFromSql + @"
//                        WHERE s.scan_id = :scanId";

//                    var flat = await conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(
//                        getSql, new { scanId }, trans);

//                    if (flat == null)
//                        throw new KeyNotFoundException($"Scan not found. ScanId: {scanId}");

//                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");
//                    var durationMinutes = CalculateDurationMinutes(flat.ScanInTimeStr, now);

//                    const string updateSql = @"
//                        UPDATE saphanadb.zpp_vs_emp_scnlg
//                        SET scan_out_time = :scanOutTime,
//                            duration = :duration
//                        WHERE scan_id = :scanId 
//                          AND (scan_out_time = 0 OR scan_out_time IS NULL)";

//                    var parameters = new DynamicParameters();
//                    parameters.Add("scanOutTime", now, DbType.String);
//                    parameters.Add("duration", (object?)durationMinutes ?? DBNull.Value, DbType.Decimal);
//                    parameters.Add("scanId", scanId, DbType.String);

//                    var rows = await conn.ExecuteAsync(updateSql, parameters, trans);

//                    if (rows == 0)
//                        throw new KeyNotFoundException($"Active scan not found or already completed. ScanId: {scanId}");

//                    await trans.CommitAsync();

//                    flat.ScanOutTimeStr = now;
//                    flat.DurationMinutes = durationMinutes?.ToString();
//                    flat.ScanStatus = "COMPLETED";

//                    return MapToEmployeeScanDto(flat);
//                }
//                catch
//                {
//                    await trans.RollbackAsync();
//                    throw;
//                }
//            });
//        }

//        private static int? CalculateDurationMinutes(string scanInTimeStr, string scanOutTimeStr)
//        {
//            if (string.IsNullOrWhiteSpace(scanInTimeStr) || scanInTimeStr == "0")
//                return null;

//            var scanIn = ParseSapTimestamp(scanInTimeStr);
//            var scanOut = ParseSapTimestamp(scanOutTimeStr);

//            if (!scanIn.HasValue || !scanOut.HasValue)
//                return null;

//            var diff = scanOut.Value - scanIn.Value;
//            if (diff.TotalMinutes < 0)
//                return null;

//            return (int)Math.Floor(diff.TotalMinutes);
//        }


//        public async Task<IEnumerable<EmployeeScanDto>> GetScanHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate)
//        {
//            var sql = @"
//                SELECT 
//                    s.scan_id               AS ScanId,
//                    s.emp_id                AS EmpId,
//                    e.empname               AS EmpName,
//                    s.machine_id            AS MachineId,
//                    m.machine_tagno         AS MachineTagNo,
//                    m.machine_model         AS MachineModel,
//                    s.operation_id          AS OperationId,
//                    " + OperationNameExpr + @" AS OperationName,
//                    " + OperationSamExpr + @"  AS OperationSam,
//                    s.model_master_id       AS ModelId,
//                    modl.model_description  AS ModelDescription,
//                    s.line_id               AS LineId,
//                    l.line_name             AS LineName,
//                    CAST(s.scan_in_time  AS NVARCHAR(14)) AS ScanInTimeStr,
//                    CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
//                    CAST(s.duration AS NVARCHAR(20))      AS DurationMinutes,
//                    CASE WHEN s.scan_out_time IS NULL OR s.scan_out_time = 0 
//                         THEN 'ACTIVE' ELSE 'COMPLETED' END AS ScanStatus"
//                + ScanDetailFromSql + @"
//                WHERE s.emp_id = :empId";

//            var parameters = new DynamicParameters();
//            parameters.Add("empId", empId);

//            if (fromDate.HasValue)
//            {
//                sql += " AND s.scan_in_time >= :fromDate";
//                parameters.Add("fromDate", fromDate.Value.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
//            }
//            if (toDate.HasValue)
//            {
//                sql += " AND s.scan_in_time <= :toDate";
//                parameters.Add("toDate", toDate.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "235959");
//            }

//            sql += " ORDER BY s.scan_in_time DESC";

//            var flatResults = await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryAsync<EmployeeScanFlatDto>(sql, parameters));

//            return flatResults.Select(MapToEmployeeScanDto);
//        }

//        private static int? SafeParseDuration(string val)
//        {
//            if (string.IsNullOrWhiteSpace(val) || val == "0") return null;
//            return decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var dec)
//                ? (int?)Math.Floor(dec)
//                : null;
//        }


//        public async Task<EmployeeScanDto> AutoReopenLastScanForMachineAsync(string machineId, string operationId)
//        {
//            if (string.IsNullOrWhiteSpace(machineId))
//                return null;

//            string newScanId = null;

//            await _connectionFactory.WithConnectionAsync(async conn =>
//            {
//                using var trans = await conn.BeginTransactionAsync();
//                try
//                {
//                    // Safety 1: machine must currently have NO active scan
//                    const string activeCheckSql = @"
//                        SELECT COUNT(*) 
//                        FROM saphanadb.zpp_vs_emp_scnlg 
//                        WHERE machine_id = :machineId 
//                          AND (scan_out_time IS NULL OR scan_out_time = 0)";
//                    var activeCount = await conn.ExecuteScalarAsync<int>(activeCheckSql, new { machineId }, trans);
//                    if (activeCount > 0)
//                    {
//                        await trans.CommitAsync();
//                        return; // Someone's already scanned in — don't interfere
//                    }

//                    // Find the most recently CLOSED scan on this machine
//                    const string lastClosedSql = @"
//                        SELECT emp_id AS EmpId
//                        FROM saphanadb.zpp_vs_emp_scnlg
//                        WHERE machine_id = :machineId
//                          AND scan_out_time IS NOT NULL
//                          AND scan_out_time <> 0
//                        ORDER BY scan_out_time DESC
//                        LIMIT 1";
//                    var empId = await conn.QueryFirstOrDefaultAsync<string>(lastClosedSql, new { machineId }, trans);
//                    if (string.IsNullOrEmpty(empId))
//                    {
//                        await trans.CommitAsync();
//                        return; // No prior operator to resume
//                    }

//                    // Safety 2: that employee must not already be active elsewhere
//                    const string empActiveSql = @"
//                        SELECT COUNT(*) 
//                        FROM saphanadb.zpp_vs_emp_scnlg 
//                        WHERE emp_id = :empId 
//                          AND (scan_out_time IS NULL OR scan_out_time = 0)";
//                    var empActiveCount = await conn.ExecuteScalarAsync<int>(empActiveSql, new { empId }, trans);
//                    if (empActiveCount > 0)
//                    {
//                        await trans.CommitAsync();
//                        return; // Employee is busy on another machine now
//                    }

//                    // Operation + model from the machine's current assignment
//                    var mapping = await conn.QueryFirstOrDefaultAsync<OperationMappingDto>(
//                        MachineMappingSql, new { machineId }, trans);
//                    if (mapping == null || string.IsNullOrEmpty(mapping.OperationId))
//                    {
//                        await trans.CommitAsync();
//                        return; // Machine has no active operation assignment
//                    }

//                    const string lineSql = @"SELECT current_id FROM saphanadb.zpp_vs_machines WHERE machine_id = :machineId";
//                    var lineId = await conn.ExecuteScalarAsync<string>(lineSql, new { machineId }, trans);
//                    if (string.IsNullOrWhiteSpace(lineId) || lineId == "0")
//                    {
//                        await trans.CommitAsync();
//                        return; // Unassigned machine
//                    }

//                    newScanId = await _idGenerator.GetNextIdAsync("zpp_vs_emp_scnlg", "scan_id", _connectionFactory);
//                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");

//                    const string insertSql = @"
//                        INSERT INTO saphanadb.zpp_vs_emp_scnlg 
//                            (scan_id, emp_id, machine_id, operation_id, model_master_id, line_id, 
//                             scan_in_time, created_at)
//                        VALUES 
//                            (:scanId, :empId, :machineId, :operationId, :modelId, :lineId, 
//                             :scanInTime, :createdAt)";

//                    await conn.ExecuteAsync(insertSql, new
//                    {
//                        scanId = newScanId,
//                        empId,
//                        machineId,
//                        operationId = mapping.OperationId,
//                        modelId = mapping.ModelMasterId ?? "",
//                        lineId = lineId ?? "",
//                        scanInTime = now,
//                        createdAt = now
//                    }, trans);

//                    await trans.CommitAsync();
//                    _logger.LogInformation(
//                        "Auto re-scanned employee {EmpId} into machine {MachineId} under operation {OperationId}",
//                        empId, machineId, mapping.OperationId);
//                }
//                catch
//                {
//                    await trans.RollbackAsync();
//                    throw;
//                }
//            });

//            return newScanId == null ? null : await GetScanByIdAsync(newScanId);
//        }

//        private async Task EnsureMachineAssignedToLineAsync(IDbConnection conn, IDbTransaction trans, string machineTagNo, string lineId)
//        {
//            if (string.IsNullOrWhiteSpace(lineId) || lineId == "0")
//                throw new InvalidOperationException(
//                    $"Machine {machineTagNo} is not assigned to any production line. Please assign it to a line before scanning in.");

//            const string lineCheckSql = @"SELECT COUNT(*) FROM saphanadb.ZPP_VS_LINE WHERE line_id = :lineId";
//            var lineExists = await conn.ExecuteScalarAsync<int>(lineCheckSql, new { lineId }, trans);

//            if (lineExists == 0)
//                throw new InvalidOperationException(
//                    $"Machine {machineTagNo} is not assigned to a valid production line. Please contact an admin.");
//        }

//        // Reusable SELECT for "active scan with full display details", used by CompleteScanByTagNoAsync.
//        private const string ActiveScanDetailSql = @"
//            SELECT 
//                s.scan_id               AS ScanId,
//                s.emp_id                AS EmpId,
//                e.empname               AS EmpName,
//                s.machine_id            AS MachineId,
//                m.machine_tagno         AS MachineTagNo,
//                m.machine_model         AS MachineModel,
//                s.operation_id          AS OperationId,
//                " + OperationNameExpr + @" AS OperationName,
//                " + OperationSamExpr + @"  AS OperationSam,
//                s.model_master_id       AS ModelId,
//                modl.model_description  AS ModelDescription,
//                m.current_id            AS LineId,
//                l.line_name             AS LineName,
//                CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTimeStr,
//                CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
//                CAST(s.duration AS NVARCHAR(20)) AS DurationMinutes,
//                'ACTIVE'                AS ScanStatus"
//            + ScanDetailFromSql + @"
//            WHERE s.emp_id = :empId 
//              AND s.machine_id = :machineId
//              AND (s.scan_out_time IS NULL OR s.scan_out_time = 0)
//            ORDER BY s.scan_in_time DESC
//            LIMIT 1";

//        public async Task<EmployeeScanDto> GetActiveScanWithDetailsAsync(string empId)
//        {
//            const string sql = @"
//                SELECT 
//                    s.scan_id               AS ScanId,
//                    s.emp_id                AS EmpId,
//                    e.empname               AS EmpName,
//                    s.machine_id            AS MachineId,
//                    m.machine_tagno         AS MachineTagNo,
//                    m.machine_model         AS MachineModel,
//                    s.operation_id          AS OperationId,
//                    " + OperationNameExpr + @" AS OperationName,
//                    " + OperationSamExpr + @"  AS OperationSam,
//                    s.model_master_id       AS ModelId,
//                    modl.model_description  AS ModelDescription,
//                    m.current_id            AS LineId,
//                    l.line_name             AS LineName,
//                    CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTimeStr,
//                    CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
//                    CAST(s.duration AS NVARCHAR(20)) AS DurationMinutes,
//                    'ACTIVE'                AS ScanStatus"
//                + ScanDetailFromSql + @"
//                WHERE s.emp_id = :empId 
//                  AND (s.scan_out_time IS NULL OR s.scan_out_time = 0)
//                ORDER BY s.scan_in_time DESC
//                LIMIT 1";

//            var parameters = new DynamicParameters();
//            parameters.Add("empId", empId, DbType.String, size: 50);

//            var flat = await _connectionFactory.WithConnectionAsync(conn =>
//                conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(sql, parameters));

//            return flat == null ? null : MapToEmployeeScanDto(flat);
//        }
//    }
//}
using Dapper;
using Microsoft.Extensions.Options;
using System.Data;
using System.Globalization;
using System.Text;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;
using Virtual_Sweing_Unit_Web_Based.Models.Options;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    /*
     * ======================================================================================
     *  OPERATION SOURCES
     * ======================================================================================
     *  LEGACY  : saphanadb.zpp_vs_operation   (operation_id, operation_name, operation_sam, ...)
     *  CURRENT : saphanadb.zpp_vs_op_master   (op_m_id, op_name, op_sam, ...)
     *
     *  Operation ids can exist in BOTH tables, so the two tables are NEVER joined together.
     *  Scan history is split by date instead (ScanHistory:NewModuleStartDate in appsettings.json):
     *
     *      scan_in_time <  NewModuleStartDate  -> LEGACY history  (zpp_vs_operation)
     *      scan_in_time >= NewModuleStartDate  -> CURRENT history (zpp_vs_op_master)
     *
     *  Live logic (scan-in, scan-out, active scans, re-open) always uses the CURRENT tables.
     * ======================================================================================
     */
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<EmployeeRepository> _logger;
        private readonly IIdGeneratorService _idGenerator;
        private readonly IOptionsMonitor<ScanHistoryOptions> _scanHistoryOptions;

        public EmployeeRepository(
            SapHanaConnectionFactory connectionFactory,
            ILogger<EmployeeRepository> logger,
            IIdGeneratorService idGenerator,
            IOptionsMonitor<ScanHistoryOptions> scanHistoryOptions)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _idGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
            _scanHistoryOptions = scanHistoryOptions ?? throw new ArgumentNullException(nameof(scanHistoryOptions));
        }

        private static string FormatDateForHana(DateTime? date) =>
            (date ?? DateTime.UtcNow).ToString("yyyy-MM-dd HH:mm:ss");

        private static string FormatDateOnlyForHana(DateTime? date) =>
            (date ?? DateTime.UtcNow).ToString("yyyy-MM-dd");

        // =====================================================================
        // SHARED SQL: what is this machine currently assigned to? (CURRENT tables)
        // =====================================================================
        private const string MachineMappingSql = @"
            SELECT
                TRIM(o.op_m_id)                                      AS OperationId,
                o.op_name                                            AS OperationName,
                CAST(COALESCE(mo.op_sam, o.op_sam) AS NVARCHAR(30))  AS OperationSam,
                a.model_master_id                                    AS ModelMasterId,
                mm.model_description                                 AS ModelDescription
            FROM saphanadb.zpp_vs_mdlopmach x
            JOIN saphanadb.zpp_vs_machines m     ON m.machine_id = x.machine_id
            JOIN saphanadb.zpp_vs_model_asg a    ON a.assignment_id = x.asg_id
                                                AND a.is_active = 1
                                                AND a.line_id = m.current_id
            JOIN saphanadb.zpp_vs_modl_op_n mo      ON mo.mdl_op_id = x.mdl_op_id
                                                AND TRIM(mo.is_active) = '1'
            JOIN saphanadb.zpp_vs_op_master o    ON o.op_m_id = mo.op_m_id
            LEFT JOIN saphanadb.zpp_vs_model mm  ON mm.model_master_id = a.model_master_id
            WHERE x.machine_id = :machineId
              AND (x.end_date IS NULL OR x.end_date = 0 OR x.end_date > TO_BIGINT(TO_VARCHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')))
            LIMIT 1";

        // =====================================================================
        // SHARED SQL FRAGMENTS: operation lookup for a scan row (scan table aliased "s",
        // operation table aliased "o" in both variants so the rest of each query is identical).
        // =====================================================================

        // LEGACY: zpp_vs_operation (same join the scan history originally used)
        private const string LegacyOperationJoinSql = @"
            LEFT JOIN saphanadb.zpp_vs_operation o   ON s.operation_id = o.operation_id";
        private const string LegacyOperationNameExpr = "o.operation_name";
        private const string LegacyOperationSamExpr = "CAST(o.operation_sam AS NVARCHAR(30))";

        // CURRENT: zpp_vs_op_master
        private const string CurrentOperationJoinSql = @"
            LEFT JOIN saphanadb.zpp_vs_op_master o   ON TRIM(o.op_m_id) = TRIM(CAST(s.operation_id AS NVARCHAR(50)))";
        private const string CurrentOperationNameExpr = "o.op_name";
        private const string CurrentOperationSamExpr = "CAST(o.op_sam AS NVARCHAR(30))";

        // Common FROM + JOINs for every "scan with full display details" query.
        private const string ScanDetailFromHeadSql = @"
            FROM saphanadb.zpp_vs_emp_scnlg s
            LEFT JOIN saphanadb.zpp_emplist e        ON s.emp_id = e.empno
            LEFT JOIN saphanadb.zpp_vs_machines m    ON s.machine_id = m.machine_id";

        private const string ScanDetailFromTailSql = @"
            LEFT JOIN saphanadb.zpp_vs_model modl    ON s.model_master_id = modl.model_master_id
            LEFT JOIN saphanadb.ZPP_VS_LINE l        ON m.current_id = l.line_id";

        private const string LegacyScanDetailFromSql = ScanDetailFromHeadSql + LegacyOperationJoinSql + ScanDetailFromTailSql;
        private const string CurrentScanDetailFromSql = ScanDetailFromHeadSql + CurrentOperationJoinSql + ScanDetailFromTailSql;

        // =====================================================================
        // EMPLOYEE METHODS
        // =====================================================================

        public async Task<string?> GetMachineIdByTagNoAsync(string machineTagNo)
        {
            const string sql = @"
                SELECT machine_id 
                FROM saphanadb.zpp_vs_machines 
                WHERE machine_tagno = :tagNo
                ORDER BY machine_id
                LIMIT 1";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<string>(sql, new { tagNo = machineTagNo }));
        }

        public async Task<EmployeeDto> GetByIdAsync(string empId)
        {
            const string sql = @"
                SELECT 
                    empno AS EmpId, 
                    empname AS EmpName
                FROM saphanadb.zpp_emplist
                WHERE empno = :empId";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<EmployeeDto>(sql, new { EmpId = empId }));
        }

        public async Task<IEnumerable<EmployeeDto>> GetAllAsync()
        {
            const string sql = @"
                SELECT 
                    empno AS EmpId, 
                    empname AS EmpName
                FROM saphanadb.zpp_emplist
                ORDER BY empname";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<EmployeeDto>(sql));
        }

        public async Task<IEnumerable<EmployeeDto>> SearchAsync(string searchTerm)
        {
            const string sql = @"
                SELECT 
                    empno AS EmpId, 
                    empname AS EmpName
                FROM saphanadb.zpp_emplist
                WHERE UPPER(empno) LIKE UPPER(:search) OR UPPER(empname) LIKE UPPER(:search)
                ORDER BY empname";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<EmployeeDto>(sql, new { search = $"%{searchTerm}%" }));
        }

        // =====================================================================
        // SCAN HISTORY (READ) — split by ScanHistory:NewModuleStartDate
        //   LEGACY  = scans BEFORE the cutoff, operations from zpp_vs_operation
        //   CURRENT = scans ON/AFTER the cutoff, operations from zpp_vs_op_master
        // Duration is always derived from the timestamps.
        // =====================================================================
        private enum ScanHistorySource { Legacy, Current }

        // Cutoff as the yyyyMMddHHmmss number stored in zpp_vs_emp_scnlg.scan_in_time
        private long GetNewModuleStartTimestamp() =>
            long.Parse(
                _scanHistoryOptions.CurrentValue.NewModuleStartDate.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture);

        private static long ToSapTimestamp(DateTime value) =>
            long.Parse(value.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

        private async Task<IEnumerable<EmployeeScanDto>> QueryScanHistoryAsync(
    ScanHistorySource source, string? empId, DateTime? fromDate, DateTime? toDate)
        {
            var legacy = source == ScanHistorySource.Legacy;
            var nameExpr = legacy ? LegacyOperationNameExpr : CurrentOperationNameExpr;
            var samExpr = legacy ? LegacyOperationSamExpr : CurrentOperationSamExpr;
            var fromSql = legacy ? LegacyScanDetailFromSql : CurrentScanDetailFromSql;

            var sql = new StringBuilder(@"
        SELECT
            s.scan_id               AS ScanId,
            s.emp_id                AS EmpId,
            e.empname               AS EmpName,
            s.machine_id            AS MachineId,
            m.machine_tagno         AS MachineTagNo,
            m.machine_model         AS MachineModel,
            (
                SELECT CAST(MAX(x.is_add_mch) AS NVARCHAR(10))
                FROM saphanadb.zpp_vs_mdlopmach x
                WHERE x.machine_id = s.machine_id
                  AND (x.end_date IS NULL OR x.end_date = 0 OR x.end_date > s.scan_in_time)
            )                       AS IsAddMch,
            s.operation_id          AS OperationId,
            " + nameExpr + @"       AS OperationName,
            " + samExpr + @"        AS OperationSam,
            s.model_master_id       AS ModelId,
            modl.model_description  AS ModelDescription,
            m.current_id            AS LineId,
            l.line_name             AS LineName,
            CAST(s.scan_in_time  AS NVARCHAR(14)) AS ScanInTimeStr,
            CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
            CASE
                WHEN s.scan_out_time IS NULL OR s.scan_out_time = 0 THEN
                    CAST(FLOOR(SECONDS_BETWEEN(
                        TO_TIMESTAMP(s.scan_in_time, 'YYYYMMDDHH24MISS'),
                        CURRENT_TIMESTAMP) / 60) AS INTEGER)
                ELSE
                    CAST(FLOOR(SECONDS_BETWEEN(
                        TO_TIMESTAMP(s.scan_in_time, 'YYYYMMDDHH24MISS'),
                        TO_TIMESTAMP(s.scan_out_time, 'YYYYMMDDHH24MISS')) / 60) AS INTEGER)
            END AS DurationMinutes,
            CASE
                WHEN s.scan_out_time IS NULL OR s.scan_out_time = 0 THEN 'ACTIVE'
                ELSE 'COMPLETED'
            END AS ScanStatus");

            sql.Append(fromSql);
            sql.AppendLine(" WHERE 1=1");

            var parameters = new DynamicParameters();

            // Split point between legacy and current history
            sql.AppendLine(legacy ? " AND s.scan_in_time < :cutoff" : " AND s.scan_in_time >= :cutoff");
            parameters.Add("cutoff", GetNewModuleStartTimestamp());

            if (!string.IsNullOrWhiteSpace(empId))
            {
                sql.AppendLine(" AND s.emp_id = :empId");
                parameters.Add("empId", empId, DbType.String, size: 50);
            }

            if (fromDate.HasValue)
            {
                sql.AppendLine(" AND s.scan_in_time >= :fromDate");
                parameters.Add("fromDate", ToSapTimestamp(fromDate.Value.Date));
            }

            if (toDate.HasValue)
            {
                var endOfDay = toDate.Value.Date.AddDays(1).AddTicks(-1);
                sql.AppendLine(" AND s.scan_in_time <= :toDate");
                parameters.Add("toDate", ToSapTimestamp(endOfDay));
            }

            sql.AppendLine(" ORDER BY s.scan_in_time DESC");

            var flatResults = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.QueryAsync<EmployeeScanFlatDto>(sql.ToString(), parameters));

            return flatResults.Select(MapToEmployeeScanDto).ToList();
        }

        /// <summary>LEGACY history (all employees): scans before the cutoff, operations from zpp_vs_operation.</summary>
        public Task<IEnumerable<EmployeeScanDto>> GetAllScanHistoryAsync(DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(ScanHistorySource.Legacy, null, fromDate, toDate);

        /// <summary>CURRENT history (all employees): scans on/after the cutoff, operations from zpp_vs_op_master.</summary>
 
        public Task<IEnumerable<EmployeeScanDto>> GetScanHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(ScanHistorySource.Legacy, empId, fromDate, toDate);

        /// <summary>CURRENT history (all employees): scans on/after the cutoff, operations from zpp_vs_op_master.</summary>
        public Task<IEnumerable<EmployeeScanDto>> GetAllCurrentScanHistoryAsync(DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(ScanHistorySource.Current, null, fromDate, toDate);

        /// <summary>CURRENT history for one employee.</summary>
        public Task<IEnumerable<EmployeeScanDto>> GetCurrentScanHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(ScanHistorySource.Current, empId, fromDate, toDate);

        private class EmployeeScanFlatDto
        {
            public string ScanId { get; set; }
            public string EmpId { get; set; }
            public string EmpName { get; set; }
            public string MachineId { get; set; }
            public string MachineTagNo { get; set; }
            public string MachineModel { get; set; }
            public string OperationId { get; set; }
            public string OperationName { get; set; }
            public string OperationSam { get; set; }
            public string ModelId { get; set; }
            public string ModelDescription { get; set; }
            public string LineId { get; set; }
            public string LineName { get; set; }
            public string ScanInTimeStr { get; set; }
            public string ScanOutTimeStr { get; set; }
            public string? DurationMinutes { get; set; }
            public string ScanStatus { get; set; }
            public string? IsAddMch { get; set; }
        }

        // ===================================================================
        // MAPPING & PARSING HELPERS
        // ===================================================================
        private static EmployeeScanDto MapToEmployeeScanDto(EmployeeScanFlatDto f)
        {
            var scanIn = ParseSapTimestamp(f.ScanInTimeStr);
            var scanOut = ParseSapTimestamp(f.ScanOutTimeStr);

            return new EmployeeScanDto
            {
                ScanId = long.TryParse(f.ScanId, out var sid) ? sid : 0,
                EmpId = f.EmpId,
                EmpName = f.EmpName,
                MachineId = SafeParseInt(f.MachineId),
                MachineTagNo = f.MachineTagNo,
                MachineModel = f.MachineModel,
                OperationId = SafeParseInt(f.OperationId),
                OperationName = f.OperationName,
                OperationSam = SafeParseDecimal(f.OperationSam),
                ModelId = SafeParseInt(f.ModelId),
                ModelDescription = f.ModelDescription,
                LineId = SafeParseInt(f.LineId),
                LineName = f.LineName,
                ScanInTime = scanIn,
                ScanOutTime = scanOut,
                ScanStatus = f.ScanStatus ?? (scanIn.HasValue && !scanOut.HasValue ? "ACTIVE" : "COMPLETED"),
                DurationMinutes = SafeParseDuration(f.DurationMinutes),
                IsAddMch = f.IsAddMch,
            };
        }

        private static int? SafeParseInt(string val) =>
            int.TryParse(val?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var res) ? res : null;

        private static decimal? SafeParseDecimal(string val) =>
            decimal.TryParse(val?.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var res) ? res : null;

        private static DateTime? ParseSapTimestamp(string val)
        {
            if (string.IsNullOrWhiteSpace(val) || val == "0") return null;

            return DateTime.TryParseExact(val, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
                ? dt
                : null;
        }

        // =====================================================================
        // SCAN IN — single connection, single transaction, no post-commit re-read
        // (live logic: CURRENT assignment tables only)
        // =====================================================================
        public async Task<EmployeeScanDto> CreateScanAsync(string empId, string machineTagNo)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    // NOTE: employee existence is already validated by the service layer
                    // (EmployeeService.ProcessScanInAsync calls GetByIdAsync first).

                    // Get machine ID, its current line, tag, and model in one go
                    const string machineSql = @"
                        SELECT 
                            machine_id     AS MachineId, 
                            current_id     AS CurrentId, 
                            machine_tagno  AS MachineTagNo, 
                            machine_model  AS MachineModel
                        FROM saphanadb.zpp_vs_machines 
                        WHERE UPPER(TRIM(machine_tagno)) = UPPER(TRIM(:tagNo))
                        ORDER BY machine_id
                        LIMIT 1";
                    var machine = await conn.QueryFirstOrDefaultAsync<MachineLookupDto>(
                        machineSql, new { tagNo = machineTagNo }, trans);

                    if (machine == null || string.IsNullOrEmpty(machine.MachineId))
                        throw new InvalidOperationException($"Machine not found with tag: {machineTagNo}");

                    var machineId = machine.MachineId;
                    var lineId = machine.CurrentId;
                    await EnsureMachineAssignedToLineAsync(conn, trans, machineTagNo, lineId);

                    // Check machine not already in use
                    const string activeCheckSql = @"
                        SELECT COUNT(*) 
                        FROM saphanadb.zpp_vs_emp_scnlg 
                        WHERE machine_id = :machineId 
                        AND (scan_out_time IS NULL OR scan_out_time = 0)";
                    var activeCount = await conn.ExecuteScalarAsync<int>(activeCheckSql, new { machineId }, trans);
                    if (activeCount > 0)
                        throw new InvalidOperationException(
                            $"Machine {machineTagNo} is already in use. Please complete the current scan first.");

                    // The operation + model this machine is assigned to (new assignment tables)
                    var mapping = await conn.QueryFirstOrDefaultAsync<OperationMappingDto>(
                        MachineMappingSql, new { machineId }, trans);

                    if (mapping == null || string.IsNullOrEmpty(mapping.OperationId))
                        throw new InvalidOperationException($"No operation configured for machine: {machineId}");

                    // Line name and employee name for the response DTO (cheap, same connection)
                    string? lineName = null;
                    if (!string.IsNullOrWhiteSpace(lineId) && lineId != "0")
                    {
                        const string lineNameSql = "SELECT line_name FROM saphanadb.ZPP_VS_LINE WHERE line_id = :lineId";
                        lineName = await conn.ExecuteScalarAsync<string>(lineNameSql, new { lineId }, trans);
                    }

                    const string empNameSql = "SELECT empname FROM saphanadb.zpp_emplist WHERE empno = :empId";
                    var empName = await conn.ExecuteScalarAsync<string>(empNameSql, new { empId }, trans);

                    // Generate ID (in-memory, essentially free — see IIdGeneratorService)
                    var newScanId = await _idGenerator.GetNextIdAsync("zpp_vs_emp_scnlg", "scan_id", _connectionFactory);
                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");

                    const string insertSql = @"
                        INSERT INTO saphanadb.zpp_vs_emp_scnlg 
                            (scan_id, emp_id, machine_id, operation_id, model_master_id, line_id, 
                             scan_in_time, created_at)
                        VALUES 
                            (:scanId, :empId, :machineId, :operationId, :modelId, :lineId, 
                             :scanInTime, :createdAt)";

                    await conn.ExecuteAsync(insertSql, new
                    {
                        scanId = newScanId,
                        empId,
                        machineId,
                        operationId = mapping.OperationId,
                        modelId = mapping.ModelMasterId ?? "",
                        lineId = lineId ?? "",
                        scanInTime = now,
                        createdAt = now
                    }, trans);

                    await trans.CommitAsync();

                    // Build the return DTO from data already in hand — no re-read needed.
                    return new EmployeeScanDto
                    {
                        ScanId = long.Parse(newScanId),
                        EmpId = empId,
                        EmpName = empName,
                        MachineId = SafeParseInt(machineId),
                        MachineTagNo = machine.MachineTagNo,
                        MachineModel = machine.MachineModel,
                        OperationId = SafeParseInt(mapping.OperationId),
                        OperationName = mapping.OperationName,
                        OperationSam = SafeParseDecimal(mapping.OperationSam),
                        ModelId = SafeParseInt(mapping.ModelMasterId),
                        ModelDescription = mapping.ModelDescription,
                        LineId = SafeParseInt(lineId),
                        LineName = lineName,
                        ScanInTime = ParseSapTimestamp(now),
                        ScanOutTime = null,
                        ScanStatus = "ACTIVE",
                        DurationMinutes = null
                    };
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        private class MachineLookupDto
        {
            public string MachineId { get; set; }
            public string CurrentId { get; set; }
            public string MachineTagNo { get; set; }
            public string MachineModel { get; set; }
        }

        private class OperationMappingDto
        {
            public string OperationId { get; set; }
            public string OperationName { get; set; }
            public string OperationSam { get; set; }
            public string ModelMasterId { get; set; }
            public string ModelDescription { get; set; }
        }


        public async Task<int> TransferActiveScansForMachineAsync(string machineId, string? newOperationId)
        {
            if (string.IsNullOrWhiteSpace(machineId)) return 0;

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    // 1. Find all currently-open scans on this machine
                    const string activeScansSql = @"
                        SELECT scan_id, emp_id, scan_in_time
                        FROM saphanadb.zpp_vs_emp_scnlg
                        WHERE machine_id = :machineId
                          AND (scan_out_time IS NULL OR scan_out_time = 0)";

                    var activeScans = (await conn.QueryAsync<(string ScanId, string EmpId, string ScanInTime)>(
                        activeScansSql, new { machineId }, trans)).ToList();

                    if (activeScans.Count == 0)
                    {
                        await trans.CommitAsync();
                        return 0;
                    }

                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");

                    // 2. Close every open scan on this machine
                    const string closeSql = @"
                        UPDATE saphanadb.zpp_vs_emp_scnlg
                        SET scan_out_time = :now,
                            duration = :duration
                        WHERE scan_id = :scanId";

                    foreach (var scan in activeScans)
                    {
                        var duration = CalculateDurationMinutes(scan.ScanInTime, now);
                        await conn.ExecuteAsync(closeSql, new
                        {
                            now,
                            duration = (object?)duration ?? DBNull.Value,
                            scanId = scan.ScanId
                        }, trans);
                    }

                    // 3. Re-open a fresh scan for each affected employee under the machine's CURRENT assignment
                    if (!string.IsNullOrWhiteSpace(newOperationId))
                    {
                        var mapping = await conn.QueryFirstOrDefaultAsync<OperationMappingDto>(
                            MachineMappingSql, new { machineId }, trans);

                        if (mapping == null || string.IsNullOrEmpty(mapping.OperationId))
                        {
                            _logger.LogWarning(
                                "Machine {MachineId} has no active operation assignment; {Count} scan(s) were closed but not re-opened",
                                machineId, activeScans.Count);
                        }
                        else
                        {
                            const string lineSql = @"
                                SELECT current_id FROM saphanadb.zpp_vs_machines WHERE machine_id = :machineId";
                            var lineId = await conn.ExecuteScalarAsync<string>(
                                lineSql, new { machineId }, trans);

                            foreach (var scan in activeScans)
                            {
                                var newScanId = await _idGenerator.GetNextIdAsync("zpp_vs_emp_scnlg", "scan_id", _connectionFactory);

                                const string insertSql = @"
                                    INSERT INTO saphanadb.zpp_vs_emp_scnlg
                                        (scan_id, emp_id, machine_id, operation_id, model_master_id, line_id,
                                         scan_in_time, created_at)
                                    VALUES
                                        (:scanId, :empId, :machineId, :operationId, :modelId, :lineId,
                                         :scanInTime, :createdAt)";

                                await conn.ExecuteAsync(insertSql, new
                                {
                                    scanId = newScanId,
                                    empId = scan.EmpId,
                                    machineId,
                                    operationId = mapping.OperationId,
                                    modelId = mapping.ModelMasterId ?? "",
                                    lineId = lineId ?? "",
                                    scanInTime = now,
                                    createdAt = now
                                }, trans);
                            }
                        }
                    }

                    await trans.CommitAsync();
                    _logger.LogInformation(
                        "Transferred {Count} active scan(s) on machine {MachineId} (re-open requested: {Reopen})",
                        activeScans.Count, machineId, !string.IsNullOrWhiteSpace(newOperationId));

                    return activeScans.Count;
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        // =====================================================================
        // SCAN OUT (by tag) — single connection, no post-commit re-read
        // =====================================================================
        public async Task<EmployeeScanDto> CompleteScanByTagNoAsync(string empId, string machineTagNo)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    // 1. Get machine ID
                    var machineId = await conn.QueryFirstOrDefaultAsync<string>(
                        @"SELECT machine_id 
                          FROM saphanadb.zpp_vs_machines 
                          WHERE machine_tagno = :tagNo
                          ORDER BY machine_id
                          LIMIT 1",
                        new { tagNo = machineTagNo }, trans);

                    if (string.IsNullOrEmpty(machineId))
                        throw new InvalidOperationException($"Machine not found: {machineTagNo}");

                    // 2. Get the active scan with all display fields needed for the response
                    var flat = await conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(
                        ActiveScanDetailSql,
                        new { empId, machineId }, trans);

                    if (flat == null)
                        throw new InvalidOperationException("No active scan found");

                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");
                    var durationMinutes = CalculateDurationMinutes(flat.ScanInTimeStr, now);

                    // 3. Update scan
                    var rows = await conn.ExecuteAsync(
                        @"UPDATE saphanadb.zpp_vs_emp_scnlg
                          SET scan_out_time = :scanOutTime,
                              duration = :duration
                          WHERE scan_id = :scanId
                            AND (scan_out_time IS NULL OR scan_out_time = 0)",
                        new
                        {
                            scanOutTime = now,
                            duration = (object?)durationMinutes ?? DBNull.Value,
                            scanId = flat.ScanId
                        },
                        trans);

                    if (rows == 0)
                        throw new InvalidOperationException("Scan already completed or not found");

                    await trans.CommitAsync();

                    flat.ScanOutTimeStr = now;
                    flat.DurationMinutes = durationMinutes?.ToString();
                    flat.ScanStatus = "COMPLETED";

                    return MapToEmployeeScanDto(flat);
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        public async Task<EmployeeScanDto> GetScanByIdAsync(string scanId)
        {
            const string sql = @"
                SELECT 
                    s.scan_id               AS ScanId,
                    s.emp_id                AS EmpId,
                    e.empname               AS EmpName,
                    s.machine_id            AS MachineId,
                    m.machine_tagno         AS MachineTagNo,
                    m.machine_model         AS MachineModel,
                    s.operation_id          AS OperationId,
                    " + CurrentOperationNameExpr + @" AS OperationName,
                    " + CurrentOperationSamExpr + @"  AS OperationSam,
                    s.model_master_id       AS ModelId,
                    modl.model_description  AS ModelDescription,
                    m.current_id            AS LineId,
                    l.line_name             AS LineName,
                    CAST(s.scan_in_time  AS NVARCHAR(14)) AS ScanInTimeStr,
                    CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
                    CAST(s.duration AS NVARCHAR(20)) AS DurationMinutes,
                    CASE WHEN s.scan_out_time IS NULL OR s.scan_out_time = 0 
                         THEN 'ACTIVE' ELSE 'COMPLETED' END AS ScanStatus"
                + CurrentScanDetailFromSql + @"
                WHERE s.scan_id = :scanId";

            var flat = await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(sql, new { scanId }));

            return flat == null ? null : MapToEmployeeScanDto(flat);
        }

        public async Task<IEnumerable<ActiveScanDto>> GetAllActiveScansAsync()
        {
            // Driven from the scan table; the operation comes from the CURRENT table (zpp_vs_op_master).
            // No assignment-table joins here, so several assignments can't multiply one active scan into several rows.
            const string sql = @"
                SELECT
                    s.scan_id AS ScanId,
                    s.emp_id AS EmpId,
                    e.empname AS EmpName,
                    m.machine_tagno AS MachineTagNo,
                    " + CurrentOperationNameExpr + @" AS OperationName,
                    modl.model_description AS ModelDescription,
                    s.line_id AS LineId,
                    CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTime,
                    TO_DECIMAL(
                        SECONDS_BETWEEN(
                            TO_TIMESTAMP(s.scan_in_time, 'YYYYMMDDHH24MISS'),
                            CURRENT_TIMESTAMP
                        ) / 60.0,
                        10, 2
                    ) AS DurationMinutes"
                + CurrentScanDetailFromSql + @"
                WHERE s.scan_out_time IS NULL OR s.scan_out_time = 0
                ORDER BY s.scan_in_time DESC";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<ActiveScanDto>(sql));
        }

        // =====================================================================
        // COMPLETE SCAN BY ID — single connection, no post-commit re-read
        // =====================================================================
        public async Task<EmployeeScanDto> CompleteScanAsync(string scanId)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    const string getSql = @"
                        SELECT 
                            s.scan_id               AS ScanId,
                            s.emp_id                AS EmpId,
                            e.empname               AS EmpName,
                            s.machine_id            AS MachineId,
                            m.machine_tagno         AS MachineTagNo,
                            m.machine_model         AS MachineModel,
                            s.operation_id          AS OperationId,
                            " + CurrentOperationNameExpr + @" AS OperationName,
                            " + CurrentOperationSamExpr + @"  AS OperationSam,
                            s.model_master_id       AS ModelId,
                            modl.model_description  AS ModelDescription,
                            m.current_id            AS LineId,
                            l.line_name             AS LineName,
                            CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTimeStr"
                        + CurrentScanDetailFromSql + @"
                        WHERE s.scan_id = :scanId";

                    var flat = await conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(
                        getSql, new { scanId }, trans);

                    if (flat == null)
                        throw new KeyNotFoundException($"Scan not found. ScanId: {scanId}");

                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");
                    var durationMinutes = CalculateDurationMinutes(flat.ScanInTimeStr, now);

                    const string updateSql = @"
                        UPDATE saphanadb.zpp_vs_emp_scnlg
                        SET scan_out_time = :scanOutTime,
                            duration = :duration
                        WHERE scan_id = :scanId 
                          AND (scan_out_time = 0 OR scan_out_time IS NULL)";

                    var parameters = new DynamicParameters();
                    parameters.Add("scanOutTime", now, DbType.String);
                    parameters.Add("duration", (object?)durationMinutes ?? DBNull.Value, DbType.Decimal);
                    parameters.Add("scanId", scanId, DbType.String);

                    var rows = await conn.ExecuteAsync(updateSql, parameters, trans);

                    if (rows == 0)
                        throw new KeyNotFoundException($"Active scan not found or already completed. ScanId: {scanId}");

                    await trans.CommitAsync();

                    flat.ScanOutTimeStr = now;
                    flat.DurationMinutes = durationMinutes?.ToString();
                    flat.ScanStatus = "COMPLETED";

                    return MapToEmployeeScanDto(flat);
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        private static int? CalculateDurationMinutes(string scanInTimeStr, string scanOutTimeStr)
        {
            if (string.IsNullOrWhiteSpace(scanInTimeStr) || scanInTimeStr == "0")
                return null;

            var scanIn = ParseSapTimestamp(scanInTimeStr);
            var scanOut = ParseSapTimestamp(scanOutTimeStr);

            if (!scanIn.HasValue || !scanOut.HasValue)
                return null;

            var diff = scanOut.Value - scanIn.Value;
            if (diff.TotalMinutes < 0)
                return null;

            return (int)Math.Floor(diff.TotalMinutes);
        }

        private static int? SafeParseDuration(string val)
        {
            if (string.IsNullOrWhiteSpace(val) || val == "0") return null;
            return decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var dec)
                ? (int?)Math.Floor(dec)
                : null;
        }


        public async Task<EmployeeScanDto> AutoReopenLastScanForMachineAsync(string machineId, string operationId)
        {
            if (string.IsNullOrWhiteSpace(machineId))
                return null;

            string newScanId = null;

            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    // Safety 1: machine must currently have NO active scan
                    const string activeCheckSql = @"
                        SELECT COUNT(*) 
                        FROM saphanadb.zpp_vs_emp_scnlg 
                        WHERE machine_id = :machineId 
                          AND (scan_out_time IS NULL OR scan_out_time = 0)";
                    var activeCount = await conn.ExecuteScalarAsync<int>(activeCheckSql, new { machineId }, trans);
                    if (activeCount > 0)
                    {
                        await trans.CommitAsync();
                        return; // Someone's already scanned in — don't interfere
                    }

                    // Find the most recently CLOSED scan on this machine
                    const string lastClosedSql = @"
                        SELECT emp_id AS EmpId
                        FROM saphanadb.zpp_vs_emp_scnlg
                        WHERE machine_id = :machineId
                          AND scan_out_time IS NOT NULL
                          AND scan_out_time <> 0
                        ORDER BY scan_out_time DESC
                        LIMIT 1";
                    var empId = await conn.QueryFirstOrDefaultAsync<string>(lastClosedSql, new { machineId }, trans);
                    if (string.IsNullOrEmpty(empId))
                    {
                        await trans.CommitAsync();
                        return; // No prior operator to resume
                    }

                    // Safety 2: that employee must not already be active elsewhere
                    const string empActiveSql = @"
                        SELECT COUNT(*) 
                        FROM saphanadb.zpp_vs_emp_scnlg 
                        WHERE emp_id = :empId 
                          AND (scan_out_time IS NULL OR scan_out_time = 0)";
                    var empActiveCount = await conn.ExecuteScalarAsync<int>(empActiveSql, new { empId }, trans);
                    if (empActiveCount > 0)
                    {
                        await trans.CommitAsync();
                        return; // Employee is busy on another machine now
                    }

                    // Operation + model from the machine's current assignment
                    var mapping = await conn.QueryFirstOrDefaultAsync<OperationMappingDto>(
                        MachineMappingSql, new { machineId }, trans);
                    if (mapping == null || string.IsNullOrEmpty(mapping.OperationId))
                    {
                        await trans.CommitAsync();
                        return; // Machine has no active operation assignment
                    }

                    const string lineSql = @"SELECT current_id FROM saphanadb.zpp_vs_machines WHERE machine_id = :machineId";
                    var lineId = await conn.ExecuteScalarAsync<string>(lineSql, new { machineId }, trans);
                    if (string.IsNullOrWhiteSpace(lineId) || lineId == "0")
                    {
                        await trans.CommitAsync();
                        return; // Unassigned machine
                    }

                    newScanId = await _idGenerator.GetNextIdAsync("zpp_vs_emp_scnlg", "scan_id", _connectionFactory);
                    var now = DateTime.Now.ToString("yyyyMMddHHmmss");

                    const string insertSql = @"
                        INSERT INTO saphanadb.zpp_vs_emp_scnlg 
                            (scan_id, emp_id, machine_id, operation_id, model_master_id, line_id, 
                             scan_in_time, created_at)
                        VALUES 
                            (:scanId, :empId, :machineId, :operationId, :modelId, :lineId, 
                             :scanInTime, :createdAt)";

                    await conn.ExecuteAsync(insertSql, new
                    {
                        scanId = newScanId,
                        empId,
                        machineId,
                        operationId = mapping.OperationId,
                        modelId = mapping.ModelMasterId ?? "",
                        lineId = lineId ?? "",
                        scanInTime = now,
                        createdAt = now
                    }, trans);

                    await trans.CommitAsync();
                    _logger.LogInformation(
                        "Auto re-scanned employee {EmpId} into machine {MachineId} under operation {OperationId}",
                        empId, machineId, mapping.OperationId);
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });

            return newScanId == null ? null : await GetScanByIdAsync(newScanId);
        }

        private async Task EnsureMachineAssignedToLineAsync(IDbConnection conn, IDbTransaction trans, string machineTagNo, string lineId)
        {
            if (string.IsNullOrWhiteSpace(lineId) || lineId == "0")
                throw new InvalidOperationException(
                    $"Machine {machineTagNo} is not assigned to any production line. Please assign it to a line before scanning in.");

            const string lineCheckSql = @"SELECT COUNT(*) FROM saphanadb.ZPP_VS_LINE WHERE line_id = :lineId";
            var lineExists = await conn.ExecuteScalarAsync<int>(lineCheckSql, new { lineId }, trans);

            if (lineExists == 0)
                throw new InvalidOperationException(
                    $"Machine {machineTagNo} is not assigned to a valid production line. Please contact an admin.");
        }

        // Reusable SELECT for "active scan with full display details", used by CompleteScanByTagNoAsync.
        private const string ActiveScanDetailSql = @"
            SELECT 
                s.scan_id               AS ScanId,
                s.emp_id                AS EmpId,
                e.empname               AS EmpName,
                s.machine_id            AS MachineId,
                m.machine_tagno         AS MachineTagNo,
                m.machine_model         AS MachineModel,
                s.operation_id          AS OperationId,
                " + CurrentOperationNameExpr + @" AS OperationName,
                " + CurrentOperationSamExpr + @"  AS OperationSam,
                s.model_master_id       AS ModelId,
                modl.model_description  AS ModelDescription,
                m.current_id            AS LineId,
                l.line_name             AS LineName,
                CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTimeStr,
                CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
                CAST(s.duration AS NVARCHAR(20)) AS DurationMinutes,
                'ACTIVE'                AS ScanStatus"
            + CurrentScanDetailFromSql + @"
            WHERE s.emp_id = :empId 
              AND s.machine_id = :machineId
              AND (s.scan_out_time IS NULL OR s.scan_out_time = 0)
            ORDER BY s.scan_in_time DESC
            LIMIT 1";

        public async Task<EmployeeScanDto> GetActiveScanWithDetailsAsync(string empId)
        {
            const string sql = @"
                SELECT 
                    s.scan_id               AS ScanId,
                    s.emp_id                AS EmpId,
                    e.empname               AS EmpName,
                    s.machine_id            AS MachineId,
                    m.machine_tagno         AS MachineTagNo,
                    m.machine_model         AS MachineModel,
                    s.operation_id          AS OperationId,
                    " + CurrentOperationNameExpr + @" AS OperationName,
                    " + CurrentOperationSamExpr + @"  AS OperationSam,
                    s.model_master_id       AS ModelId,
                    modl.model_description  AS ModelDescription,
                    m.current_id            AS LineId,
                    l.line_name             AS LineName,
                    CAST(s.scan_in_time AS NVARCHAR(14)) AS ScanInTimeStr,
                    CAST(s.scan_out_time AS NVARCHAR(14)) AS ScanOutTimeStr,
                    CAST(s.duration AS NVARCHAR(20)) AS DurationMinutes,
                    'ACTIVE'                AS ScanStatus"
                + CurrentScanDetailFromSql + @"
                WHERE s.emp_id = :empId 
                  AND (s.scan_out_time IS NULL OR s.scan_out_time = 0)
                ORDER BY s.scan_in_time DESC
                LIMIT 1";

            var parameters = new DynamicParameters();
            parameters.Add("empId", empId, DbType.String, size: 50);

            var flat = await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<EmployeeScanFlatDto>(sql, parameters));

            return flat == null ? null : MapToEmployeeScanDto(flat);
        }
    }
}



