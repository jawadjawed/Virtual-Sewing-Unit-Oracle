using System.Globalization;
using System.Text;
using Dapper;
using Microsoft.Extensions.Options;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;
using Virtual_Sweing_Unit_Web_Based.Models.Options;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<EmployeeRepository> _logger;
        private readonly IOptionsMonitor<ScanHistoryOptions> _scanHistoryOptions;

        // Serialises SCAN_ID generation (MAX+1) inside this process. Replace with a sequence when the DBA creates one.
        private static readonly SemaphoreSlim ScanIdLock = new(1, 1);

        private const string S = "LKSERP";

        public EmployeeRepository(
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<EmployeeRepository> logger,
            IOptionsMonitor<ScanHistoryOptions> scanHistoryOptions)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _scanHistoryOptions = scanHistoryOptions ?? throw new ArgumentNullException(nameof(scanHistoryOptions));
        }

        // What is this machine currently assigned to?
        private const string MachineMappingSql = $@"
            SELECT o.OP_M_ID                         AS OperationId,
                   o.OP_NAME                         AS OperationName,
                   COALESCE(mo.OP_SAM, o.OP_SAM)     AS OperationSam,
                   a.MODLE_MASTER_ID                 AS ModelMasterId,
                   mm.MODEL_DESCRIPTION              AS ModelDescription
              FROM {S}.ZPP_VS_MDLOPMACH x
              JOIN {S}.ZPP_VS_MACHINES m     ON m.MACHINE_ID = x.MACHINE_ID
              JOIN {S}.ZPP_VS_MODEL_ASG a    ON a.ASSIGNMENT_ID = x.ASG_ID
                                            
                                            AND A.FLOW = m.CURRENT_ID
              JOIN {S}.ZPP_VS_MODL_OP_N mo   ON mo.MDL_OP_ID = x.MDL_OP_ID
                                           
                                           
              JOIN {S}.ZPP_VS_OP_MASTER o    ON o.OP_M_ID = mo.OP_M_ID
              LEFT JOIN {S}.ZPP_VS_MODEL mm  ON mm.MODEL_MASTER_ID = a.MODLE_MASTER_ID
             WHERE x.MACHINE_ID = :MachineId
               AND (x.END_DATE IS NULL OR x.END_DATE > SYSDATE)
             FETCH FIRST 1 ROWS ONLY";

        private const string ScanSelect = $@"
            SELECT s.SCAN_ID            AS ScanId,
                   s.EMP_ID             AS EmpId,
                   e.EMPNAME            AS EmpName,
                   s.MACHINE_ID         AS MachineId,
                   m.MACHINE_TAGNO      AS MachineTagNo,
                   m.MACHINE_MODEL      AS MachineModel,
                   (SELECT MAX(TO_CHAR(x.IS_ADD_MACH))
                      FROM {S}.ZPP_VS_MDLOPMACH x
                     WHERE x.MACHINE_ID = s.MACHINE_ID
                       AND (x.END_DATE IS NULL OR x.END_DATE > s.SCAN_IN_TIME)) AS IsAddMch,
                   s.OPERATION_ID       AS OperationId,
                   o.OP_NAME            AS OperationName,
                   o.OP_SAM             AS OperationSam,
                   s.MODEL_MASTER_ID    AS ModelId,
                   modl.MODEL_DESCRIPTION AS ModelDescription,
                   s.FLOW               AS LineId,
                   l.LINE_NAME          AS LineName,
                   s.SCAN_IN_TIME       AS ScanInTime,
                   s.SCAN_OUT_TIME      AS ScanOutTime,
                   FLOOR((NVL(s.SCAN_OUT_TIME, SYSDATE) - s.SCAN_IN_TIME) * 1440) AS DurationMinutes,
                   CASE WHEN s.SCAN_OUT_TIME IS NULL THEN 'ACTIVE' ELSE 'COMPLETED' END AS ScanStatus
              FROM {S}.ZPP_VS_EMP_SCNLG s
              LEFT JOIN {S}.ZPP_EMPLIST e          ON s.EMP_ID = e.EMPNO
              LEFT JOIN {S}.ZPP_VS_MACHINES m      ON s.MACHINE_ID = m.MACHINE_ID
              LEFT JOIN {S}.ZPP_VS_OP_MASTER o     ON o.OP_M_ID = s.OPERATION_ID
              LEFT JOIN {S}.ZPP_VS_MODEL modl      ON s.MODEL_MASTER_ID = modl.MODEL_MASTER_ID
              LEFT JOIN {S}.ZPP_VS_LINE l          ON s.FLOW = l.LINE_ID";

      
        private sealed class EmpRow
        {
            public decimal EmpId { get; set; }
            public string? EmpName { get; set; }
        }

        private sealed class ScanRow
        {
            public decimal ScanId { get; set; }
            public decimal? EmpId { get; set; }
            public string? EmpName { get; set; }
            public decimal? MachineId { get; set; }
            public string? MachineTagNo { get; set; }
            public string? MachineModel { get; set; }
            public string? IsAddMch { get; set; }
            public decimal? OperationId { get; set; }
            public string? OperationName { get; set; }
            public decimal? OperationSam { get; set; }
            public decimal? ModelId { get; set; }
            public string? ModelDescription { get; set; }
            public decimal? LineId { get; set; }
            public string? LineName { get; set; }
            public DateTime? ScanInTime { get; set; }
            public DateTime? ScanOutTime { get; set; }
            public decimal? DurationMinutes { get; set; }
            public string? ScanStatus { get; set; }
        }

        private sealed class MachineLookupRow
        {
            public decimal MachineId { get; set; }
            public decimal? CurrentId { get; set; }
            public string? MachineTagNo { get; set; }
            public string? MachineModel { get; set; }
        }

        private sealed class OperationMappingRow
        {
            public decimal OperationId { get; set; }
            public string? OperationName { get; set; }
            public decimal? OperationSam { get; set; }
            public decimal? ModelMasterId { get; set; }
            public string? ModelDescription { get; set; }
        }

        private sealed class OpenScanRow
        {
            public decimal ScanId { get; set; }
            public decimal EmpId { get; set; }
        }

       
        private static bool TryNum(string? s, out decimal n) =>
            decimal.TryParse(s?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n);

        private static int? ToInt(decimal? v) => v.HasValue ? (int)v.Value : null;

        private static EmployeeScanDto Map(ScanRow f)
        {
            int? minutes = f.DurationMinutes.HasValue && f.DurationMinutes.Value >= 0
                ? (int)Math.Floor(f.DurationMinutes.Value) : null;

            return new EmployeeScanDto
            {
                ScanId = (long)f.ScanId,
                EmpId = f.EmpId?.ToString("0") ?? "",
                EmpName = f.EmpName,
                MachineId = ToInt(f.MachineId),
                MachineTagNo = f.MachineTagNo,
                MachineModel = f.MachineModel,
                OperationId = ToInt(f.OperationId),
                OperationName = f.OperationName,
                OperationSam = f.OperationSam,
                ModelId = ToInt(f.ModelId),
                ModelDescription = f.ModelDescription,
                LineId = ToInt(f.LineId),
                LineName = f.LineName,
                ScanInTime = f.ScanInTime,
                ScanOutTime = f.ScanOutTime,
                ScanStatus = f.ScanStatus ?? (f.ScanOutTime.HasValue ? "COMPLETED" : "ACTIVE"),
                DurationMinutes = minutes,
                IsAddMch = f.IsAddMch
            };
        }

        /// <summary>EBY = logged-in user (falls back to the scanned employee); EIP = client IP.</summary>
        private string SafeEby(decimal fallbackEmpId)
        {
            try { return _client.GetEmployeeId(); }
            catch { return fallbackEmpId.ToString("0"); }
        }

        private async Task<decimal> NextScanIdAsync() =>
            await _db.ExecuteScalarAsync<decimal?>($"SELECT NVL(MAX(SCAN_ID), 0) + 1 FROM {S}.ZPP_VS_EMP_SCNLG") ?? 1;

        // NOTE: ODP.NET binds by position, so the :names must stay in the same order as the parameter object.
        private async Task InsertScanAsync(decimal scanId, decimal empId, decimal machineId,
            decimal operationId, decimal? modelId, decimal? lineId, DateTime now)
        {
            const string sql = $@"
                INSERT INTO {S}.ZPP_VS_EMP_SCNLG
                       (SCAN_ID, EMP_ID, MACHINE_ID, OPERATION_ID, MODEL_MASTER_ID, FLOW,
                        SCAN_IN_TIME, EBY, CREATED_DATE, EIP)
                VALUES (:ScanId, :EmpId, :MachineId, :OperationId, :ModelId, :Flow,
                        :ScanIn, :Eby, :CreatedDate, :Eip)";

            await _db.ExecuteAsync(sql, new
            {
                ScanId = scanId,
                EmpId = empId,
                MachineId = machineId,
                OperationId = operationId,
                ModelId = modelId,
                Flow = lineId,
                ScanIn = now,
                Eby = SafeEby(empId),
                CreatedDate = now,
                Eip = _client.GetIpAddress()
            });
        }

       
        public async Task<string?> GetMachineIdByTagNoAsync(string machineTagNo)
        {
            const string sql = $@"
                SELECT MACHINE_ID
                  FROM {S}.ZPP_VS_MACHINES
                 WHERE UPPER(TRIM(MACHINE_TAGNO)) = UPPER(TRIM(:TagNo))
                 ORDER BY MACHINE_ID
                 FETCH FIRST 1 ROWS ONLY";

            var id = await _db.QueryFirstOrDefaultAsync<decimal?>(sql, new { TagNo = machineTagNo });
            return id?.ToString("0");
        }

        public async Task<EmployeeDto> GetByIdAsync(string empId)
        {
            if (!TryNum(empId, out var id)) return null!;

            const string sql = $@"
                SELECT EMPNO AS EmpId, EMPNAME AS EmpName
                  FROM {S}.ZPP_EMPLIST
                 WHERE EMPNO = :EmpId";

            var row = await _db.QueryFirstOrDefaultAsync<EmpRow>(sql, new { EmpId = id });
            return row == null ? null! : new EmployeeDto { EmpId = row.EmpId.ToString("0"), EmpName = row.EmpName };
        }

        public async Task<IEnumerable<EmployeeDto>> GetAllAsync()
        {
            const string sql = $@"
                SELECT EMPNO AS EmpId, EMPNAME AS EmpName
                  FROM {S}.ZPP_EMPLIST
                 ORDER BY EMPNAME";

            var rows = await _db.QueryAsync<EmpRow>(sql);
            return rows.Select(r => new EmployeeDto { EmpId = r.EmpId.ToString("0"), EmpName = r.EmpName }).ToList();
        }

        public async Task<IEnumerable<EmployeeDto>> SearchAsync(string searchTerm)
        {
            const string sql = $@"
                SELECT EMPNO AS EmpId, EMPNAME AS EmpName
                  FROM {S}.ZPP_EMPLIST
                 WHERE TO_CHAR(EMPNO) LIKE :Search1
                    OR UPPER(EMPNAME) LIKE UPPER(:Search2)
                 ORDER BY EMPNAME";

            var like = $"%{searchTerm}%";
            var rows = await _db.QueryAsync<EmpRow>(sql, new { Search1 = like, Search2 = like });
            return rows.Select(r => new EmployeeDto { EmpId = r.EmpId.ToString("0"), EmpName = r.EmpName }).ToList();
        }

      
        private DateTime Cutoff => _scanHistoryOptions.CurrentValue.NewModuleStartDate;

        private async Task<IEnumerable<EmployeeScanDto>> QueryScanHistoryAsync(
            bool legacy, string? empId, DateTime? fromDate, DateTime? toDate)
        {
            var sql = new StringBuilder(ScanSelect);
            sql.AppendLine(" WHERE 1=1");

            // Parameters are added in the same order as they appear in the SQL (positional binding).
            var args = new DynamicParameters();

            sql.AppendLine(legacy ? " AND s.SCAN_IN_TIME < :Cutoff" : " AND s.SCAN_IN_TIME >= :Cutoff");
            args.Add("Cutoff", Cutoff);

            if (!string.IsNullOrWhiteSpace(empId))
            {
                if (!TryNum(empId, out var emp)) return Array.Empty<EmployeeScanDto>();
                sql.AppendLine(" AND s.EMP_ID = :EmpId");
                args.Add("EmpId", emp);
            }
            if (fromDate.HasValue)
            {
                sql.AppendLine(" AND s.SCAN_IN_TIME >= :FromDate");
                args.Add("FromDate", fromDate.Value.Date);
            }
            if (toDate.HasValue)
            {
                sql.AppendLine(" AND s.SCAN_IN_TIME < :ToDate");        // whole "to" day
                args.Add("ToDate", toDate.Value.Date.AddDays(1));
            }

            sql.AppendLine(" ORDER BY s.SCAN_IN_TIME DESC");

            var rows = await _db.QueryAsync<ScanRow>(sql.ToString(), args);
            return rows.Select(Map).ToList();
        }

        public Task<IEnumerable<EmployeeScanDto>> GetAllScanHistoryAsync(DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(true, null, fromDate, toDate);

        public Task<IEnumerable<EmployeeScanDto>> GetScanHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(true, empId, fromDate, toDate);

        public Task<IEnumerable<EmployeeScanDto>> GetAllCurrentScanHistoryAsync(DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(false, null, fromDate, toDate);

        public Task<IEnumerable<EmployeeScanDto>> GetCurrentScanHistoryAsync(string empId, DateTime? fromDate, DateTime? toDate) =>
            QueryScanHistoryAsync(false, empId, fromDate, toDate);

       
        public async Task<EmployeeScanDto> CreateScanAsync(string empId, string machineTagNo)
        {
            if (!TryNum(empId, out var emp))
                throw new InvalidOperationException($"Employee id '{empId}' is not valid.");

            await ScanIdLock.WaitAsync();
            try
            {
                return await _db.InTransactionAsync(async () =>
                {
                    // Employee existence is already validated by the service layer.
                    const string machineSql = $@"
                        SELECT MACHINE_ID AS MachineId, CURRENT_ID AS CurrentId,
                               MACHINE_TAGNO AS MachineTagNo, MACHINE_MODEL AS MachineModel
                          FROM {S}.ZPP_VS_MACHINES
                         WHERE UPPER(TRIM(MACHINE_TAGNO)) = UPPER(TRIM(:TagNo))
                         ORDER BY MACHINE_ID
                         FETCH FIRST 1 ROWS ONLY";

                    var machine = await _db.QueryFirstOrDefaultAsync<MachineLookupRow>(machineSql, new { TagNo = machineTagNo })
                        ?? throw new InvalidOperationException($"Machine not found with tag: {machineTagNo}");

                    await EnsureMachineAssignedToLineAsync(machineTagNo, machine.CurrentId);

                    const string activeSql = $@"
                        SELECT COUNT(*) FROM {S}.ZPP_VS_EMP_SCNLG
                         WHERE MACHINE_ID = :MachineId AND SCAN_OUT_TIME IS NULL";
                    var active = await _db.ExecuteScalarAsync<decimal?>(activeSql, new { MachineId = machine.MachineId }) ?? 0;
                    if (active > 0)
                        throw new InvalidOperationException(
                            $"Machine {machineTagNo} is already in use. Please complete the current scan first.");

                    var mapping = await _db.QueryFirstOrDefaultAsync<OperationMappingRow>(
                        MachineMappingSql, new { MachineId = machine.MachineId })
                        ?? throw new InvalidOperationException($"No operation configured for machine: {machine.MachineId:0}");

                    var lineName = await _db.ExecuteScalarAsync<string>(
                        $"SELECT LINE_NAME FROM {S}.ZPP_VS_LINE WHERE LINE_ID = :LineId",
                        new { LineId = machine.CurrentId });

                    var empName = await _db.ExecuteScalarAsync<string>(
                        $"SELECT EMPNAME FROM {S}.ZPP_EMPLIST WHERE EMPNO = :EmpId", new { EmpId = emp });

                    var scanId = await NextScanIdAsync();
                    var now = DateTime.Now;

                    await InsertScanAsync(scanId, emp, machine.MachineId, mapping.OperationId,
                        mapping.ModelMasterId, machine.CurrentId, now);

                    return new EmployeeScanDto
                    {
                        ScanId = (long)scanId,
                        EmpId = emp.ToString("0"),
                        EmpName = empName,
                        MachineId = ToInt(machine.MachineId),
                        MachineTagNo = machine.MachineTagNo,
                        MachineModel = machine.MachineModel,
                        OperationId = ToInt(mapping.OperationId),
                        OperationName = mapping.OperationName,
                        OperationSam = mapping.OperationSam,
                        ModelId = ToInt(mapping.ModelMasterId),
                        ModelDescription = mapping.ModelDescription,
                        LineId = ToInt(machine.CurrentId),
                        LineName = lineName,
                        ScanInTime = now,
                        ScanOutTime = null,
                        ScanStatus = "ACTIVE",
                        DurationMinutes = null
                    };
                });
            }
            finally
            {
                ScanIdLock.Release();
            }
        }

        private async Task EnsureMachineAssignedToLineAsync(string machineTagNo, decimal? lineId)
        {
            if (lineId is null || lineId == 0)
                throw new InvalidOperationException(
                    $"Machine {machineTagNo} is not assigned to any production line. Please assign it to a line before scanning in.");

            var exists = await _db.ExecuteScalarAsync<decimal?>(
                $"SELECT COUNT(*) FROM {S}.ZPP_VS_LINE WHERE LINE_ID = :LineId", new { LineId = lineId }) ?? 0;

            if (exists == 0)
                throw new InvalidOperationException(
                    $"Machine {machineTagNo} is not assigned to a valid production line. Please contact an admin.");
        }

      
        public async Task<int> TransferActiveScansForMachineAsync(string machineId, string? newOperationId)
        {
            if (!TryNum(machineId, out var mach)) return 0;

            await ScanIdLock.WaitAsync();
            try
            {
                return await _db.InTransactionAsync(async () =>
                {
                    const string openSql = $@"
                        SELECT SCAN_ID AS ScanId, EMP_ID AS EmpId
                          FROM {S}.ZPP_VS_EMP_SCNLG
                         WHERE MACHINE_ID = :MachineId AND SCAN_OUT_TIME IS NULL";

                    var open = await _db.QueryAsync<OpenScanRow>(openSql, new { MachineId = mach });
                    if (open.Count == 0) return 0;

                    var now = DateTime.Now;

                    const string closeSql = $@"
                        UPDATE {S}.ZPP_VS_EMP_SCNLG
                           SET SCAN_OUT_TIME = :ScanOut
                         WHERE SCAN_ID = :ScanId";

                    foreach (var scan in open)
                        await _db.ExecuteAsync(closeSql, new { ScanOut = now, ScanId = scan.ScanId });

                    if (!string.IsNullOrWhiteSpace(newOperationId))
                    {
                        var mapping = await _db.QueryFirstOrDefaultAsync<OperationMappingRow>(
                            MachineMappingSql, new { MachineId = mach });

                        if (mapping == null)
                        {
                            _logger.LogWarning(
                                "Machine {MachineId} has no active operation assignment; {Count} scan(s) were closed but not re-opened",
                                machineId, open.Count);
                        }
                        else
                        {
                            var lineId = await _db.ExecuteScalarAsync<decimal?>(
                                $"SELECT CURRENT_ID FROM {S}.ZPP_VS_MACHINES WHERE MACHINE_ID = :MachineId",
                                new { MachineId = mach });

                            foreach (var scan in open)
                            {
                                var newId = await NextScanIdAsync();   // sees this transaction's own inserts
                                await InsertScanAsync(newId, scan.EmpId, mach, mapping.OperationId,
                                    mapping.ModelMasterId, lineId, now);
                            }
                        }
                    }

                    _logger.LogInformation(
                        "Transferred {Count} active scan(s) on machine {MachineId} (re-open requested: {Reopen})",
                        open.Count, machineId, !string.IsNullOrWhiteSpace(newOperationId));

                    return open.Count;
                });
            }
            finally
            {
                ScanIdLock.Release();
            }
        }

       

        public async Task<EmployeeScanDto> CompleteScanByTagNoAsync(string empId, string machineTagNo)
        {
            if (!TryNum(empId, out var emp))
                throw new InvalidOperationException($"Employee id '{empId}' is not valid.");

            return await _db.InTransactionAsync(async () =>
            {
                var machineId = await _db.QueryFirstOrDefaultAsync<decimal?>(
                    $@"SELECT MACHINE_ID FROM {S}.ZPP_VS_MACHINES
                        WHERE UPPER(TRIM(MACHINE_TAGNO)) = UPPER(TRIM(:TagNo))
                        ORDER BY MACHINE_ID
                        FETCH FIRST 1 ROWS ONLY",
                    new { TagNo = machineTagNo })
                    ?? throw new InvalidOperationException($"Machine not found: {machineTagNo}");

                var flat = await _db.QueryFirstOrDefaultAsync<ScanRow>(
                    ScanSelect + @"
                     WHERE s.EMP_ID = :EmpId
                       AND s.MACHINE_ID = :MachineId
                       AND s.SCAN_OUT_TIME IS NULL
                     ORDER BY s.SCAN_IN_TIME DESC
                     FETCH FIRST 1 ROWS ONLY",
                    new { EmpId = emp, MachineId = machineId })
                    ?? throw new InvalidOperationException("No active scan found");

                return await CloseScanAsync(flat);
            });
        }

        public async Task<EmployeeScanDto> CompleteScanAsync(string scanId)
        {
            if (!TryNum(scanId, out var id))
                throw new KeyNotFoundException($"Scan not found. ScanId: {scanId}");

            return await _db.InTransactionAsync(async () =>
            {
                var flat = await _db.QueryFirstOrDefaultAsync<ScanRow>(
                    ScanSelect + " WHERE s.SCAN_ID = :ScanId", new { ScanId = id })
                    ?? throw new KeyNotFoundException($"Scan not found. ScanId: {scanId}");

                return await CloseScanAsync(flat, keyNotFound: true);
            });
        }

        private async Task<EmployeeScanDto> CloseScanAsync(ScanRow flat, bool keyNotFound = false)
        {
            var now = DateTime.Now;

            var rows = await _db.ExecuteAsync(
                $@"UPDATE {S}.ZPP_VS_EMP_SCNLG
                      SET SCAN_OUT_TIME = :ScanOut
                    WHERE SCAN_ID = :ScanId
                      AND SCAN_OUT_TIME IS NULL",
                new { ScanOut = now, ScanId = flat.ScanId });

            if (rows == 0)
            {
                if (keyNotFound)
                    throw new KeyNotFoundException($"Active scan not found or already completed. ScanId: {flat.ScanId:0}");
                throw new InvalidOperationException("Scan already completed or not found");
            }

            flat.ScanOutTime = now;
            flat.ScanStatus = "COMPLETED";
            flat.DurationMinutes = flat.ScanInTime.HasValue
                ? (decimal)Math.Floor((now - flat.ScanInTime.Value).TotalMinutes)
                : null;

            return Map(flat);
        }

      

        public async Task<EmployeeScanDto> GetScanByIdAsync(string scanId)
        {
            if (!TryNum(scanId, out var id)) return null!;

            var flat = await _db.QueryFirstOrDefaultAsync<ScanRow>(
                ScanSelect + " WHERE s.SCAN_ID = :ScanId", new { ScanId = id });

            return flat == null ? null! : Map(flat);
        }

        public async Task<EmployeeScanDto> GetActiveScanWithDetailsAsync(string empId)
        {
            if (!TryNum(empId, out var emp)) return null!;

            var flat = await _db.QueryFirstOrDefaultAsync<ScanRow>(
                ScanSelect + @"
                 WHERE s.EMP_ID = :EmpId AND s.SCAN_OUT_TIME IS NULL
                 ORDER BY s.SCAN_IN_TIME DESC
                 FETCH FIRST 1 ROWS ONLY",
                new { EmpId = emp });

            return flat == null ? null! : Map(flat);
        }

        public async Task<IEnumerable<ActiveScanDto>> GetAllActiveScansAsync()
        {
           
            const string sql = $@"
                SELECT TO_CHAR(s.SCAN_ID)  AS ScanId,
                       TO_CHAR(s.EMP_ID)   AS EmpId,
                       e.EMPNAME           AS EmpName,
                       m.MACHINE_TAGNO     AS MachineTagNo,
                       o.OP_NAME           AS OperationName,
                       modl.MODEL_DESCRIPTION AS ModelDescription,
                       TO_CHAR(s.FLOW)     AS LineId,
                       TO_CHAR(s.SCAN_IN_TIME, 'YYYYMMDDHH24MISS') AS ScanInTime,
                       ROUND((SYSDATE - s.SCAN_IN_TIME) * 1440, 2) AS DurationMinutes
                  FROM {S}.ZPP_VS_EMP_SCNLG s
                  LEFT JOIN {S}.ZPP_EMPLIST e       ON s.EMP_ID = e.EMPNO
                  LEFT JOIN {S}.ZPP_VS_MACHINES m   ON s.MACHINE_ID = m.MACHINE_ID
                  LEFT JOIN {S}.ZPP_VS_OP_MASTER o  ON o.OP_M_ID = s.OPERATION_ID
                  LEFT JOIN {S}.ZPP_VS_MODEL modl   ON s.MODEL_MASTER_ID = modl.MODEL_MASTER_ID
                 WHERE s.SCAN_OUT_TIME IS NULL
                 ORDER BY s.SCAN_IN_TIME DESC";

            return await _db.QueryAsync<ActiveScanDto>(sql);
        }

    

        public async Task<EmployeeScanDto> AutoReopenLastScanForMachineAsync(string machineId, string operationId)
        {
            if (!TryNum(machineId, out var mach)) return null!;

            await ScanIdLock.WaitAsync();
            decimal? newScanId;
            try
            {
                newScanId = await _db.InTransactionAsync<decimal?>(async () =>
                {
                    // Safety 1: machine must currently have NO active scan
                    var active = await _db.ExecuteScalarAsync<decimal?>(
                        $"SELECT COUNT(*) FROM {S}.ZPP_VS_EMP_SCNLG WHERE MACHINE_ID = :MachineId AND SCAN_OUT_TIME IS NULL",
                        new { MachineId = mach }) ?? 0;
                    if (active > 0) return null;

                    // Most recently CLOSED scan on this machine
                    var empId = await _db.QueryFirstOrDefaultAsync<decimal?>(
                        $@"SELECT EMP_ID FROM {S}.ZPP_VS_EMP_SCNLG
                            WHERE MACHINE_ID = :MachineId AND SCAN_OUT_TIME IS NOT NULL
                            ORDER BY SCAN_OUT_TIME DESC
                            FETCH FIRST 1 ROWS ONLY",
                        new { MachineId = mach });
                    if (empId is null) return null;

                    // Safety 2: that employee must not already be active elsewhere
                    var empActive = await _db.ExecuteScalarAsync<decimal?>(
                        $"SELECT COUNT(*) FROM {S}.ZPP_VS_EMP_SCNLG WHERE EMP_ID = :EmpId AND SCAN_OUT_TIME IS NULL",
                        new { EmpId = empId }) ?? 0;
                    if (empActive > 0) return null;

                    var mapping = await _db.QueryFirstOrDefaultAsync<OperationMappingRow>(
                        MachineMappingSql, new { MachineId = mach });
                    if (mapping == null) return null;

                    var lineId = await _db.ExecuteScalarAsync<decimal?>(
                        $"SELECT CURRENT_ID FROM {S}.ZPP_VS_MACHINES WHERE MACHINE_ID = :MachineId",
                        new { MachineId = mach });
                    if (lineId is null || lineId == 0) return null;

                    var id = await NextScanIdAsync();
                    await InsertScanAsync(id, empId.Value, mach, mapping.OperationId,
                        mapping.ModelMasterId, lineId, DateTime.Now);

                    _logger.LogInformation(
                        "Auto re-scanned employee {EmpId} into machine {MachineId} under operation {OperationId}",
                        empId, machineId, mapping.OperationId);

                    return id;
                });
            }
            finally
            {
                ScanIdLock.Release();
            }

            return newScanId is null ? null! : await GetScanByIdAsync(newScanId.Value.ToString("0"));
        }
    }
}