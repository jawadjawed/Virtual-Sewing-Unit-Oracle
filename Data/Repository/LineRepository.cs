using Dapper;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;

using Virtual_Sweing_Unit_Web_Based.Models.Entities;
using Virtual_Sweing_Unit_Web_Based.Data;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class LineRepository : ILineRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private const string LineTable = "ZPP_VS_LINE";
        private const string MachineTable = "ZPP_VS_MACHINES";
        private const string BrandTable = "ZPP_VS_MACHBRND";
        private const string TypeTable = "ZPP_VS_MACHTYP";
        private const string UnitTable = "ZPP_VS_UNIT";
        private const string ModelAsgTable = "ZPP_VS_MODEL_ASG";
        private const string MdlOpMachTable = "ZPP_VS_MDLOPMACH";
        private const string ModelTable = "ZPP_VS_MODEL";
        private const string ModelOpTable = "ZPP_VS_MODL_OP_N";
        private const string OpMasterTable = "ZPP_VS_OP_MASTER";
        private const string CutPaperTable = "ZPP_VS_CUTPRCV";

        private static string PadCol(string col) => $"LPAD(TRIM({col}), 10, '0')";
        private static string PadId(int id) => id.ToString().PadLeft(10, '0');

        private string BuildUsageSql(string extraWhere) => $@"
SELECT
    mc.machine_tagno  AS MACHINE_TAGNO,
    mc.machine_name   AS MACHINE_NAME,
    ln.line_name      AS LINE_NAME,
    mdl.model_code    AS MODEL_CODE,
    mdl.model_name    AS MODEL_NAME,
    op.op_name        AS OP_NAME,
    ma.start_date     AS START_DATE
FROM {MachineTable} mc
INNER JOIN {MdlOpMachTable} ma ON ma.machine_id = mc.machine_id
INNER JOIN {ModelAsgTable} ga  ON ga.assignment_id = ma.asg_id
LEFT JOIN {LineTable} ln       ON ln.line_id = ga.line_id
LEFT JOIN {ModelTable} mdl     ON mdl.model_master_id = ga.model_master_id
LEFT JOIN {ModelOpTable} mo    ON mo.mdl_op_id = ma.mdl_op_id
LEFT JOIN {OpMasterTable} op   ON op.op_m_id = mo.op_m_id
WHERE ga.is_active = '1'
  AND COALESCE(ma.end_date, 0) = 0
  AND {extraWhere}
ORDER BY mc.machine_tagno, ma.start_date";

        private static MachineUsageDto MapUsage(dynamic r) => new()
        {
            MachineTagno = r.MACHINE_TAGNO?.ToString() ?? string.Empty,
            MachineName = r.MACHINE_NAME?.ToString() ?? string.Empty,
            LineName = r.LINE_NAME?.ToString() ?? string.Empty,
            ModelCode = r.MODEL_CODE?.ToString() ?? string.Empty,
            ModelName = r.MODEL_NAME?.ToString() ?? string.Empty,
            OperationName = r.OP_NAME?.ToString() ?? string.Empty,
            StartDate = r.START_DATE?.ToString() ?? string.Empty
        };

        /// Active model/operation usages of ONE machine.
        public async Task<IReadOnlyList<MachineUsageDto>> GetActiveMachineUsageAsync(int machineId)
        {
            var sql = BuildUsageSql("mc.machine_id = :MachineId");
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var rows = await conn.QueryAsync<dynamic>(sql, new { MachineId = SapIdConverter.ToSap(machineId) });
                return (IReadOnlyList<MachineUsageDto>)rows.Select(r => (MachineUsageDto)MapUsage(r)).ToList();
            });
        }

        /// Active usages for a whole line: machines currently on it OR model assignments targeting it.
        //public async Task<IReadOnlyList<MachineUsageDto>> GetActiveUsageForLineAsync(int lineId)
        //{
        //    var sql = BuildUsageSql("(ga.line_id = :LineId OR mc.current_id = :LineId)");
        //    return await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        var rows = await conn.QueryAsync<dynamic>(sql, new { LineId = SapIdConverter.ToSap(lineId) });
        //        return (IReadOnlyList<MachineUsageDto>)rows.Select(r => (MachineUsageDto)MapUsage(r)).ToList();
        //    });
        //}
        public async Task<IReadOnlyList<MachineUsageDto>> GetActiveUsageForLineAsync(int lineId)
        {
            var sql = BuildUsageSql($"({PadCol("ga.line_id")} = :LineKeyA OR {PadCol("mc.current_id")} = :LineKeyB)");
            var key = PadId(lineId);
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var rows = await conn.QueryAsync<dynamic>(sql, new { LineKeyA = key, LineKeyB = key });
                return (IReadOnlyList<MachineUsageDto>)rows.Select(r => (MachineUsageDto)MapUsage(r)).ToList();
            });
        }
        public LineRepository(SapHanaConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // ====================== QUERIES ======================

        //public async Task<IEnumerable<Line>> GetAllWithMachineCountAsync(string? werks = null, string? floorId = null)
        //{
        //    // ---------- 1. Build filters ----------
        //    var conditions = new List<string>();
        //    var parameters = new DynamicParameters();

        //    if (!string.IsNullOrWhiteSpace(werks))
        //    {
        //        conditions.Add("WERKS = :Werks");
        //        parameters.Add(":Werks", werks);
        //    }

        //    if (!string.IsNullOrWhiteSpace(floorId))
        //    {
        //        conditions.Add("FLOOR_ID = :FloorId");
        //        parameters.Add(":FloorId", floorId);
        //    }

        //    string whereClause = conditions.Count > 0
        //        ? "WHERE " + string.Join(" AND ", conditions)
        //        : string.Empty;

        //    // ---------- 2. Fetch lines ----------
        //    string linesSql = $@"
        //SELECT 
        //    LINE_ID,
        //    LINE_NAME,
        //    WERKS,
        //    FLOOR_ID
        //FROM {LineTable}
        //{whereClause}
        //ORDER BY 
        //    CASE 
        //        WHEN LINE_NAME LIKE 'LINE %'
        //        THEN TO_INT(SUBSTRING(LINE_NAME, 6))
        //        ELSE 9999
        //    END,
        //    LINE_NAME";

        //    var lines = new List<Line>();

        //    await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        var rows = await conn.QueryAsync<dynamic>(linesSql, parameters);

        //        foreach (var row in rows)
        //        {
        //            string? lineIdValue = row.LINE_ID?.ToString();

        //            if (string.IsNullOrWhiteSpace(lineIdValue))
        //                continue;

        //            lines.Add(new Line
        //            {
        //                // LINE_ID stores plain values: 1,2,3
        //                LineId = Convert.ToInt32(lineIdValue),

        //                LineName = row.LINE_NAME?.ToString() ?? string.Empty,
        //                Werks = row.WERKS?.ToString() ?? string.Empty,
        //                FloorId = row.FLOOR_ID?.ToString() ?? string.Empty,

        //                MachineCount = 0
        //            });
        //        }
        //    });

        //    if (!lines.Any())
        //        return lines;

        //    // ---------- 3. Prepare line IDs ----------
        //    var lineIds = lines
        //        .Select(l => l.LineId.ToString())
        //        .Distinct()
        //        .ToList();

        //    // ---------- 4. Fetch machine counts ----------
        //    // ---------- 4. Fetch machine counts ----------
        //    var machineCounts = new Dictionary<int, int>();

        //    await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        var machineParams = new DynamicParameters();

        //        var inClauses = new List<string>();

        //        for (int i = 0; i < lineIds.Count; i++)
        //        {
        //            string paramName = $"LineId{i}";

        //            inClauses.Add($":{paramName}");

        //            machineParams.Add(paramName, lineIds[i]);
        //        }

        //        string inSql = string.Join(", ", inClauses);

        //        string machineSql = $@"
        //SELECT 
        //    current_id,
        //    COUNT(*) AS cnt
        //FROM {MachineTable}
        //WHERE current_id IS NOT NULL
        //  AND TRIM(current_id) NOT IN ('', '0')
        //  AND current_id IN ({inSql})
        //GROUP BY current_id";

        //        var rows = await conn.QueryAsync<dynamic>(machineSql, machineParams);

        //        foreach (var row in rows)
        //        {
        //            string? currentId = row.current_id?.ToString();

        //            if (string.IsNullOrWhiteSpace(currentId))
        //                continue;

        //            int lineId = Convert.ToInt32(currentId);

        //            int count = row.cnt != null
        //                ? Convert.ToInt32(row.cnt)
        //                : 0;

        //            machineCounts[lineId] = count;
        //        }
        //    });

        //    // ---------- 5. Assign machine counts ----------
        //    foreach (var line in lines)
        //    {
        //        if (machineCounts.TryGetValue(line.LineId, out int count))
        //        {
        //            line.MachineCount = count;
        //        }
        //        else
        //        {
        //            line.MachineCount = 0;
        //        }
        //    }

        //    return lines;
        //}


        public async Task<IEnumerable<Line>> GetAllWithMachineCountAsync(string? werks = null, string? floorId = null)
        {
            var parameters = new DynamicParameters();
            var conditions = new List<string>();

            // ---------- Filters ----------
            if (!string.IsNullOrWhiteSpace(werks))
            {
                conditions.Add("l.WERKS = :Werks");
                parameters.Add(":Werks", werks);
            }

            if (!string.IsNullOrWhiteSpace(floorId))
            {
                conditions.Add("l.FLOOR_ID = :FloorId");
                parameters.Add(":FloorId", floorId);
            }

            string whereClause = conditions.Count > 0
                ? "WHERE " + string.Join(" AND ", conditions)
                : string.Empty;






            string sql = $@"
SELECT l.LINE_ID, l.LINE_NAME, l.WERKS, l.FLOOR_ID, l.UNIT_ID, u.UNIT_NAME,
       COALESCE(mc.cnt, 0) AS MACHINECOUNT
FROM {LineTable} l
LEFT JOIN {UnitTable} u
   ON LPAD(TRIM(u.UNIT_ID), 10, '0') = LPAD(TRIM(l.UNIT_ID), 10, '0')
LEFT JOIN (
    SELECT LPAD(TRIM(current_id), 10, '0') AS cid, COUNT(*) AS cnt
    FROM {MachineTable}
    WHERE current_id IS NOT NULL AND TRIM(current_id) != ''
    GROUP BY LPAD(TRIM(current_id), 10, '0')
) mc ON mc.cid = LPAD(TO_VARCHAR(l.LINE_ID), 10, '0')
{whereClause}";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var rows = await conn.QueryAsync<dynamic>(sql, parameters);

                return rows.Select(r => new Line
                {
                    LineId = Convert.ToInt32(r.LINE_ID),
                    LineName = r.LINE_NAME?.ToString() ?? string.Empty,
                    Werks = r.WERKS?.ToString() ?? string.Empty,
                    FloorId = r.FLOOR_ID?.ToString() ?? string.Empty,
                    UnitId = r.UNIT_ID?.ToString()?.Trim() ?? string.Empty,
                    UnitName = r.UNIT_NAME?.ToString() ?? string.Empty,
                    MachineCount = r.MACHINECOUNT != null ? Convert.ToInt32(r.MACHINECOUNT) : 0
                })
                .OrderBy(l => l.LineName, NaturalStringComparer.Instance)
                .ToList();
            });
        }


        public async Task<Line?> GetByIdAsync(int id)
        {
            var sql = $@"
SELECT l.LINE_ID, l.LINE_NAME, l.WERKS, l.FLOOR_ID, l.UNIT_ID, u.UNIT_NAME,
       COALESCE(mc.cnt, 0) AS MACHINECOUNT
FROM {LineTable} l
LEFT JOIN {UnitTable} u ON {PadCol("u.UNIT_ID")} = {PadCol("l.UNIT_ID")}
LEFT JOIN (
    SELECT {PadCol("current_id")} AS cid, COUNT(*) AS cnt
    FROM {MachineTable}
    WHERE current_id IS NOT NULL AND TRIM(current_id) <> ''
    GROUP BY {PadCol("current_id")}
) mc ON mc.cid = {PadCol("l.LINE_ID")}
WHERE {PadCol("l.LINE_ID")} = :Id";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, new { Id = PadId(id) });
                if (row == null) return null;

                return new Line
                {
                    LineId = id,
                    LineName = row.LINE_NAME?.ToString() ?? string.Empty,
                    Werks = row.WERKS?.ToString() ?? string.Empty,
                    FloorId = row.FLOOR_ID?.ToString() ?? string.Empty,
                    UnitId = row.UNIT_ID?.ToString()?.Trim() ?? string.Empty,
                    UnitName = row.UNIT_NAME?.ToString() ?? string.Empty,
                    MachineCount = row.MACHINECOUNT != null ? Convert.ToInt32(row.MACHINECOUNT) : 0
                };
            });
        }

        //        public async Task<Line?> GetByIdAsync(int id)
        //        {

        //            var sql = $@"
        //        SELECT l.LINE_ID, l.LINE_NAME, l.WERKS, l.FLOOR_ID, l.UNIT_ID, u.UNIT_NAME,
        //       COALESCE(COUNT(m.MACHINE_ID), 0) AS MachineCount
        //FROM {LineTable} l
        //LEFT JOIN {UnitTable} u ON TRIM(u.UNIT_ID) = TRIM(l.UNIT_ID)
        //LEFT JOIN {MachineTable} m
        //    ON m.current_id IS NOT NULL
        //    AND TRIM(m.current_id) NOT IN ('', '0')
        //    AND TO_INT(m.current_id) = TO_INT(l.LINE_ID)
        //WHERE l.LINE_ID = :Id
        //GROUP BY l.LINE_ID, l.LINE_NAME, l.WERKS, l.FLOOR_ID, l.UNIT_ID, u.UNIT_NAME";


        //            return await _connectionFactory.WithConnectionAsync(async conn =>
        //            {
        //                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, new { Id = SapIdConverter.ToSap(id) });

        //                if (row == null) return null;

        //                return new Line
        //                {
        //                    LineId = id,
        //                    LineName = row.LINE_NAME,
        //                    Werks = row.WERKS,
        //                    FloorId = row.FLOOR_ID,
        //                    MachineCount = Convert.ToInt32(row.MachineCount)
        //                };
        //            });
        //        }

        public async Task<Line?> GetByIdWithMachinesAsync(int id)
        {
            var line = await GetByIdAsync(id);
            if (line == null) return null;

            var machines = await GetMachinesAssignedToLineAsync(id);
            line.Machines = machines.ToList();
            return line;
        }

        //public async Task<bool> ExistsAsync(int id) =>
        //    await _connectionFactory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteScalarAsync<int>(
        //            $"SELECT COUNT(1) FROM {LineTable} WHERE LINE_ID = :Id",
        //            new { Id = SapIdConverter.ToSap(id) }) > 0);

        //public async Task<bool> NameExistsAsync(string lineName, int? excludeId = null)
        //{
        //    var sql = $"SELECT COUNT(1) FROM {LineTable} WHERE LINE_NAME = :Name";
        //    var parameters = new DynamicParameters();
        //    parameters.Add(":Name", lineName);
        //    if (excludeId.HasValue)
        //    {
        //        sql += " AND LINE_ID != :ExcludeId";
        //        parameters.Add(":ExcludeId", SapIdConverter.ToSap(excludeId.Value));
        //    }
        //    return await _connectionFactory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteScalarAsync<int>(sql, parameters) > 0);
        //}
        public async Task<bool> ExistsAsync(int id) =>
    await _connectionFactory.WithConnectionAsync(async conn =>
        await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(1) FROM {LineTable} WHERE {PadCol("LINE_ID")} = :Id",
            new { Id = PadId(id) }) > 0);

        public async Task<bool> NameExistsAsync(string lineName, int? excludeId = null)
        {
            var sql = $"SELECT COUNT(1) FROM {LineTable} WHERE UPPER(TRIM(LINE_NAME)) = :Name";
            var parameters = new DynamicParameters();
            parameters.Add(":Name", lineName.Trim().ToUpperInvariant());
            if (excludeId.HasValue)
            {
                sql += $" AND {PadCol("LINE_ID")} <> :ExcludeId";
                parameters.Add(":ExcludeId", PadId(excludeId.Value));
            }
            return await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(sql, parameters) > 0);
        }

        public async Task<Line> CreateAsync(Line line)
        {
            int nextId = await GetNextLineIdAsync();
            string sapId = SapIdConverter.ToSap(nextId);

            var sql = $"INSERT INTO {LineTable} (LINE_ID, LINE_NAME, WERKS, FLOOR_ID) VALUES (:Id, :Name, :Werks, :FloorId)";
            var parameters = new
            {
                Id = sapId,
                Name = line.LineName,
                Werks = line.Werks ?? string.Empty,
                FloorId = line.FloorId ?? string.Empty
            };

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, parameters));

            line.LineId = nextId;
            return line;
        }

        //public async Task UpdateAsync(Line line)
        //{
        //    var sql = $"UPDATE {LineTable} SET LINE_NAME = :Name, WERKS = :Werks, FLOOR_ID = :FloorId WHERE LINE_ID = :Id";
        //    var parameters = new
        //    {
        //        Id = SapIdConverter.ToSap(line.LineId),
        //        Name = line.LineName,
        //        Werks = line.Werks ?? string.Empty,
        //        FloorId = line.FloorId ?? string.Empty
        //    };
        //    await _connectionFactory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteAsync(sql, parameters));
        //}
        //public async Task UpdateAsync(Line line)
        //{
        //    var sapId = SapIdConverter.ToSap(line.LineId);
        //    var sql = $"UPDATE {LineTable} SET LINE_NAME = :Name, WERKS = :Werks, FLOOR_ID = :FloorId WHERE LINE_ID = :Id";
        //    var parameters = new { Id = sapId, Name = line.LineName, Werks = line.Werks ?? "", FloorId = line.FloorId ?? "" };

        //    var rowsAffected = await _connectionFactory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteAsync(sql, parameters));

        //    if (rowsAffected == 0)
        //        throw new InvalidOperationException($"Line {line.LineId} not found for update.");
        //}
        public async Task UpdateAsync(Line line)
        {
            var sql = $"UPDATE {LineTable} SET LINE_NAME = :Name, WERKS = :Werks, FLOOR_ID = :FloorId WHERE {PadCol("LINE_ID")} = :Id";
            var parameters = new { Id = PadId(line.LineId), Name = line.LineName, Werks = line.Werks ?? "", FloorId = line.FloorId ?? "" };

            var rowsAffected = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, parameters));

            if (rowsAffected == 0)
                throw new InvalidOperationException($"Line {line.LineId} not found for update.");
        }
        //public async Task DeleteAsync(int id)
        //{
        //    string sapId = SapIdConverter.ToSap(id);

        //    int machineCount = await _connectionFactory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteScalarAsync<int>(
        //            $"SELECT COUNT(1) FROM {MachineTable} WHERE current_id = :Id", new { Id = sapId }));
        //    if (machineCount > 0)
        //        throw new InvalidOperationException($"Cannot delete line {id}: {machineCount} machine(s) assigned.");

        //    int activeAssignments = await _connectionFactory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteScalarAsync<int>(
        //            @"SELECT COUNT(1) FROM zpp_vs_model_asg
        //      WHERE is_active = '1'
        //        AND LTRIM(TRIM(CAST(line_id AS NVARCHAR(50))), '0') =
        //            LTRIM(TRIM(CAST(:Id AS NVARCHAR(50))), '0')",
        //            new { Id = sapId }));
        //    if (activeAssignments > 0)
        //        throw new InvalidOperationException(
        //            $"Cannot delete line {id}: it has {activeAssignments} active model assignment(s). End them first.");

        //    await _connectionFactory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteAsync($"DELETE FROM {LineTable} WHERE LINE_ID = :Id", new { Id = sapId }));
        //}

        public async Task DeleteAsync(int id)
        {
            string key = PadId(id);

            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    int machines = await conn.ExecuteScalarAsync<int>(
                        $"SELECT COUNT(1) FROM {MachineTable} WHERE {PadCol("current_id")} = :Id",
                        new { Id = key }, trans);
                    if (machines > 0)
                        throw new InvalidOperationException(
                            $"Cannot delete this line: {machines} machine(s) are still assigned. Remove them from the line first.");

                    int assignments = await conn.ExecuteScalarAsync<int>(
                        $"SELECT COUNT(1) FROM {ModelAsgTable} WHERE is_active = '1' AND {PadCol("line_id")} = :Id",
                        new { Id = key }, trans);
                    if (assignments > 0)
                        throw new InvalidOperationException(
                            $"Cannot delete this line: it has {assignments} active model assignment(s). End them first.");

                    int cutPaper = await conn.ExecuteScalarAsync<int>(
                        $"SELECT COUNT(1) FROM {CutPaperTable} WHERE {PadCol("LINE_ID")} = :Id",
                        new { Id = key }, trans);
                    if (cutPaper > 0)
                        throw new InvalidOperationException(
                            "Cannot delete this line: it has cut paper assignments. Release them in Cut Paper Induction first.");

                    int rows = await conn.ExecuteAsync(
                        $"DELETE FROM {LineTable} WHERE {PadCol("LINE_ID")} = :Id", new { Id = key }, trans);
                    if (rows == 0)
                        throw new InvalidOperationException("Line was not found, nothing was deleted.");

                    await trans.CommitAsync();
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        // ====================== MACHINE OPERATIONS ======================
        public async Task<IEnumerable<Machine>> GetAvailableMachinesAsync()
        {
            const string sql = @"
                SELECT m.MACHINE_ID, m.MACHINE_TAGNO, m.MACHINE_NAME, m.MACHINE_MODEL,
                       m.MACHINE_CATEGORY, t.TYPE_NAME, b.BRAND_NAME
                FROM ZPP_VS_MACHINES m
                LEFT JOIN ZPP_VS_MACHTYP t ON m.TYPE_ID = t.TYPE_ID
                LEFT JOIN ZPP_VS_MACHBRND b ON m.BRAND_ID = b.BRAND_ID
                WHERE TRIM(COALESCE(m.CURRENT_ID, '')) IN ('', '0')
                ORDER BY m.MACHINE_TAGNO";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var rows = await conn.QueryAsync<dynamic>(sql);
                return rows.Select(MapMachine);
            });
        }

        //    public async Task<IEnumerable<Machine>> GetMachinesAssignedToLineAsync(int lineId)
        //    {
        //        string sapLineId = SapIdConverter.ToSap(lineId);
        //        var sql = $@"
        //SELECT m.MACHINE_ID, m.MACHINE_TAGNO, m.MACHINE_NAME, m.MACHINE_MODEL,
        //       m.MACHINE_CATEGORY, t.TYPE_NAME, b.BRAND_NAME
        //FROM {MachineTable} m
        //LEFT JOIN {TypeTable} t ON m.TYPE_ID = t.TYPE_ID
        //LEFT JOIN {BrandTable} b ON m.BRAND_ID = b.BRAND_ID
        //WHERE 
        //    m.current_id IS NOT NULL
        //    AND TRIM(m.current_id) <> ''
        //    AND m.current_id = :LineId
        //ORDER BY m.MACHINE_TAGNO";

        //        return await _connectionFactory.WithConnectionAsync(async conn =>
        //        {
        //            var rows = await conn.QueryAsync<dynamic>(sql, new { LineId = sapLineId });
        //            return rows.Select(MapMachine);
        //        });
        //    }
        //public async Task<IEnumerable<Machine>> GetMachinesAssignedToLineAsync(int lineId)
        //{
        //    string lineKey = lineId.ToString().Trim(); // IMPORTANT

        //    var sql = $@"
        //SELECT 
        //    m.MACHINE_ID,
        //    m.MACHINE_TAGNO,
        //    m.MACHINE_NAME,
        //    m.MACHINE_MODEL,
        //    m.MACHINE_CATEGORY,
        //    t.TYPE_NAME,
        //    b.BRAND_NAME
        //FROM {MachineTable} m
        //LEFT JOIN {TypeTable} t ON m.TYPE_ID = t.TYPE_ID
        //LEFT JOIN {BrandTable} b ON m.BRAND_ID = b.BRAND_ID
        //WHERE TRIM(m.current_id) = :LineId
        //ORDER BY m.MACHINE_TAGNO";

        //    return await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        var rows = await conn.QueryAsync<dynamic>(sql, new
        //        {
        //            LineId = lineKey
        //        });

        //        return rows.Select(MapMachine);
        //    });
        //}

        public async Task<IEnumerable<Machine>> GetMachinesAssignedToLineAsync(int lineId)
        {
            // ✅ MAXIMUM COMPATIBILITY: LPAD string comparison only, no regex functions
            var sql = $@"
SELECT 
    m.MACHINE_ID,
    m.MACHINE_TAGNO,
    m.MACHINE_NAME,
    m.MACHINE_MODEL,
    m.MACHINE_CATEGORY,
    t.TYPE_NAME,
    b.BRAND_NAME
FROM {MachineTable} m
LEFT JOIN {TypeTable} t ON m.TYPE_ID = t.TYPE_ID
LEFT JOIN {BrandTable} b ON m.BRAND_ID = b.BRAND_ID
WHERE m.current_id IS NOT NULL
  AND TRIM(m.current_id) != ''
  AND LPAD(TRIM(m.current_id), 10, '0') = LPAD(TO_VARCHAR(:LineId), 10, '0')
ORDER BY m.MACHINE_TAGNO";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var rows = await conn.QueryAsync<dynamic>(sql, new { LineId = lineId });
                return rows.Select(MapMachine);
            });
        }
        public async Task AssignMachineToLineAsync(int lineId, int machineId)
        {
            string sapLineId = SapIdConverter.ToSap(lineId);
            string sapMachineId = SapIdConverter.ToSap(machineId);

            if (!await ExistsAsync(lineId))
                throw new ArgumentException("Line not found.");

            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    var rows = await conn.ExecuteAsync(
                        $@"UPDATE {MachineTable}
                   SET current_id = :LineId
                   WHERE MACHINE_ID = :MachineId
                     AND TRIM(COALESCE(current_id, '')) IN ('', '0')",
                        new { LineId = sapLineId, MachineId = sapMachineId }, trans);

                    if (rows == 0)
                        throw new InvalidOperationException("Machine is not available.");

                    await NewMachineAssignmentRepository.CloseStaleMappingsInTransactionAsync(conn, trans, sapMachineId);

                    await trans.CommitAsync();
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }
        public async Task RemoveMachineFromLineAsync(int lineId, int machineId)
        {
            string sapLineId = SapIdConverter.ToSap(lineId);
            string sapMachineId = SapIdConverter.ToSap(machineId);

            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {

                    //var rows = await conn.ExecuteAsync(
                    //    $"UPDATE {MachineTable} SET current_id = '' WHERE MACHINE_ID = :MachineId AND current_id = :LineId",
                    //    new { MachineId = sapMachineId, LineId = sapLineId }, trans);
                    var rows = await conn.ExecuteAsync(
    $"UPDATE {MachineTable} SET current_id = '' WHERE MACHINE_ID = :MachineId AND {PadCol("current_id")} = :LineId",
    new { MachineId = sapMachineId, LineId = PadId(lineId) }, trans);
                    if (rows == 0)
                        throw new InvalidOperationException("Machine is not assigned to this line.");

                    // The machine left the line: close its open operation mapping(s) in the same transaction
                    await NewMachineAssignmentRepository.CloseStaleMappingsInTransactionAsync(conn, trans, sapMachineId);

                    await trans.CommitAsync();
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        // ====================== UTILS ======================
        public async Task<int> GetNextLineIdAsync() =>
            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var max = await conn.ExecuteScalarAsync<int?>(
                    $"SELECT MAX(CAST(LINE_ID AS INTEGER)) FROM {LineTable}");
                return (max ?? 0) + 1;
            });

        public async Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetDistinctPlantsAndFloorsAsync() =>
            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var plants = await conn.QueryAsync<string>(
                    $"SELECT DISTINCT WERKS FROM {LineTable} WHERE WERKS IS NOT NULL AND WERKS != '' ORDER BY WERKS");
                var floors = await conn.QueryAsync<string>(
                    $"SELECT DISTINCT FLOOR_ID FROM {LineTable} WHERE FLOOR_ID IS NOT NULL AND FLOOR_ID != '' ORDER BY FLOOR_ID");
                return (plants, floors);
            });

        // Helper to map dynamic row to Machine entity
        private static Machine MapMachine(dynamic row) => new()
        {
            MachineId = SapIdConverter.FromSap((string)row.MACHINE_ID),
            MachineTagno = (string)row.MACHINE_TAGNO,
            MachineName = (string)row.MACHINE_NAME,
            MachineModel = (string)row.MACHINE_MODEL,
            MachineCategory = (string)row.MACHINE_CATEGORY,
            Brand = row.BRAND_NAME != null ? new MachineBrand { BrandName = (string)row.BRAND_NAME } : null,
            Type = row.TYPE_NAME != null ? new MachineType { TypeName = (string)row.TYPE_NAME } : null
        };
    }
}