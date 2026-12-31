using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class LineRepository : ILineRepository
    {
        private readonly IApplicationDbContext _db;

        private const string LineTable = "ZPP_VS_LINE";      // Oracle VIEW (line_id, floor_id, line_name, unit_id, unit_name, werks)
        private const string MachineTable = "ZPP_VS_MACHINES";
        private const string BrandTable = "ZPP_VS_MACHBRND";
        private const string TypeTable = "ZPP_VS_MACHTYP";
        private const string ModelAsgTable = "ZPP_VS_MODEL_ASG";
        private const string MdlOpMachTable = "ZPP_VS_MDLOPMACH";
        private const string ModelTable = "ZPP_VS_MODEL";
        private const string ModelOpTable = "ZPP_VS_MODL_OP_N";
        private const string OpMasterTable = "ZPP_VS_OP_MASTER";
        private const string CutPaperTable = "ZPP_VS_CUTPRCV";

        public LineRepository(IApplicationDbContext db) => _db = db;

        private static string PadCol(string col) => $"LPAD(TRIM({col}), 10, '0')";
        private static string PadId(int id) => id.ToString().PadLeft(10, '0');

        // Oracle: '' is NULL, so "empty" checks must be NULL checks.
        private const string MachineFree = "COALESCE(TRIM(m.CURRENT_ID), '0') = '0'";
        private const string MachineAssigned = "TRIM(m.CURRENT_ID) IS NOT NULL";

        // ====================== MACHINE USAGE ======================
        //        private static string BuildUsageSql(string extraWhere) => $@"
        //SELECT
        //    mc.machine_tagno  AS MACHINE_TAGNO,
        //    mc.machine_name   AS MACHINE_NAME,
        //    ln.line_name      AS LINE_NAME,
        //    mdl.model_code    AS MODEL_CODE,
        //    mdl.model_name    AS MODEL_NAME,
        //    op.op_name        AS OP_NAME,
        //    ma.start_date     AS START_DATE
        //FROM {MachineTable} mc
        //INNER JOIN {MdlOpMachTable} ma ON ma.machine_id = mc.machine_id
        //INNER JOIN {ModelAsgTable} ga  ON ga.assignment_id = ma.asg_id
        //LEFT JOIN {LineTable} ln       ON {PadCol("ln.line_id")} = {PadCol("ga.flow")}
        //LEFT JOIN {ModelTable} mdl     ON mdl.model_master_id = ga.model_master_id
        //LEFT JOIN {ModelOpTable} mo    ON mo.mdl_op_id = ma.mdl_op_id
        //LEFT JOIN {OpMasterTable} op   ON op.op_m_id = mo.op_m_id
        //WHERE ga.is_active = '1'
        //  AND COALESCE(ma.end_date, 0) = 0
        //  AND {extraWhere}
        //ORDER BY mc.machine_tagno, ma.start_date";
        private static string BuildUsageSql(string extraWhere) => $@"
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
LEFT JOIN {LineTable} ln
    ON LTRIM(TRIM(TO_CHAR(ln.line_id)), '0')
     = LTRIM(TRIM(TO_CHAR(ga.flow)), '0')
LEFT JOIN {ModelTable} mdl ON mdl.model_master_id = ga.modle_master_id
LEFT JOIN {ModelOpTable} mo ON mo.mdl_op_id = ma.mdl_op_id
LEFT JOIN {OpMasterTable} op ON op.op_m_id = mo.op_m_id
WHERE ga.is_active = '1'
  AND ma.end_date IS NULL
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

        public async Task<IReadOnlyList<MachineUsageDto>> GetActiveMachineUsageAsync(int machineId)
        {
            var sql = BuildUsageSql("mc.machine_id = :MachineId");
            var rows = await _db.QueryAsync<dynamic>(sql, new { MachineId = SapIdConverter.ToSap(machineId) });
            return rows.Select(r => (MachineUsageDto)MapUsage(r)).ToList();
        }

        public async Task<IReadOnlyList<MachineUsageDto>> GetActiveUsageForLineAsync(int lineId)
        {
            var sql = BuildUsageSql(
                $"({PadCol("ga.flow")} = :LineKeyA OR {PadCol("mc.current_id")} = :LineKeyB)");
            var key = PadId(lineId);
            var rows = await _db.QueryAsync<dynamic>(sql, new { LineKeyA = key, LineKeyB = key });
            return rows.Select(r => (MachineUsageDto)MapUsage(r)).ToList();
        }

        // ====================== LINES ======================
        private const string LineSelect = @"
SELECT l.LINE_ID, l.LINE_NAME, l.WERKS, l.FLOOR_ID, l.UNIT_ID, l.UNIT_NAME,
       COALESCE(mc.cnt, 0) AS MACHINECOUNT";

        private static string MachineCountJoin => $@"
LEFT JOIN (
    SELECT {PadCol("m.CURRENT_ID")} AS cid, COUNT(*) AS cnt
    FROM {MachineTable} m
    WHERE {MachineAssigned}
    GROUP BY {PadCol("m.CURRENT_ID")}
) mc ON mc.cid = {PadCol("l.LINE_ID")}";

        private static Line MapLine(dynamic r) => new()
        {
            LineId = Convert.ToInt32(r.LINE_ID),
            LineName = r.LINE_NAME?.ToString() ?? string.Empty,
            Werks = r.WERKS?.ToString() ?? string.Empty,
            FloorId = r.FLOOR_ID?.ToString() ?? string.Empty,
            UnitId = r.UNIT_ID?.ToString()?.Trim() ?? string.Empty,
            UnitName = r.UNIT_NAME?.ToString() ?? string.Empty,
            MachineCount = r.MACHINECOUNT != null ? Convert.ToInt32(r.MACHINECOUNT) : 0
        };

        public async Task<IEnumerable<Line>> GetAllWithMachineCountAsync(string? werks = null, string? floorId = null)
        {
            var parameters = new DynamicParameters();
            var conditions = new List<string>();

            if (!string.IsNullOrWhiteSpace(werks))
            {
                conditions.Add("l.WERKS = :Werks");
                parameters.Add("Werks", werks);
            }
            if (!string.IsNullOrWhiteSpace(floorId))
            {
                conditions.Add("l.FLOOR_ID = :FloorId");
                parameters.Add("FloorId", floorId);
            }

            var where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : string.Empty;

            var sql = $@"{LineSelect}
FROM {LineTable} l
{MachineCountJoin}
{where}";

            var rows = await _db.QueryAsync<dynamic>(sql, parameters);
            return rows.Select(r => (Line)MapLine(r))
                       .OrderBy(l => l.LineName, NaturalStringComparer.Instance)
                       .ToList();
        }

        public async Task<Line?> GetByIdAsync(int id)
        {
            var sql = $@"{LineSelect}
FROM {LineTable} l
{MachineCountJoin}
WHERE {PadCol("l.LINE_ID")} = :Id";

            var row = await _db.QueryFirstOrDefaultAsync<dynamic>(sql, new { Id = PadId(id) });
            if (row == null) return null;

            var line = (Line)MapLine(row);
            line.LineId = id;
            return line;
        }

        public async Task<Line?> GetByIdWithMachinesAsync(int id)
        {
            var line = await GetByIdAsync(id);
            if (line == null) return null;

            line.Machines = (await GetMachinesAssignedToLineAsync(id)).ToList();
            return line;
        }

        public async Task<bool> ExistsAsync(int id) =>
            await _db.ExecuteScalarAsync<int>(
                $"SELECT COUNT(1) FROM {LineTable} WHERE {PadCol("LINE_ID")} = :Id",
                new { Id = PadId(id) }) > 0;

        public async Task<bool> NameExistsAsync(string lineName, int? excludeId = null)
        {
            var sql = $"SELECT COUNT(1) FROM {LineTable} WHERE UPPER(TRIM(LINE_NAME)) = :Name";
            var p = new DynamicParameters();
            p.Add("Name", lineName.Trim().ToUpperInvariant());
            if (excludeId.HasValue)
            {
                sql += $" AND {PadCol("LINE_ID")} <> :ExcludeId";
                p.Add("ExcludeId", PadId(excludeId.Value));
            }
            return await _db.ExecuteScalarAsync<int>(sql, p) > 0;
        }

        public async Task<Line> CreateAsync(Line line)
        {
            int nextId = await GetNextLineIdAsync();

            await _db.ExecuteAsync(
                $"INSERT INTO {LineTable} (LINE_ID, LINE_NAME, WERKS, FLOOR_ID) VALUES (:Id, :Name, :Werks, :FloorId)",
                new
                {
                    Id = SapIdConverter.ToSap(nextId),
                    Name = line.LineName,
                    Werks = line.Werks ?? string.Empty,
                    FloorId = line.FloorId ?? string.Empty
                });

            line.LineId = nextId;
            return line;
        }

        public async Task UpdateAsync(Line line)
        {
            var rows = await _db.ExecuteAsync(
                $"UPDATE {LineTable} SET LINE_NAME = :Name, WERKS = :Werks, FLOOR_ID = :FloorId WHERE {PadCol("LINE_ID")} = :Id",
                new { Id = PadId(line.LineId), Name = line.LineName, Werks = line.Werks ?? "", FloorId = line.FloorId ?? "" });

            if (rows == 0)
                throw new InvalidOperationException($"Line {line.LineId} not found for update.");
        }

        public async Task DeleteAsync(int id)
        {
            var key = PadId(id);

            await _db.InTransactionAsync<bool>(async () =>
            {
                int machines = await _db.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(1) FROM {MachineTable} WHERE {PadCol("current_id")} = :Id",
                    new { Id = key });
                if (machines > 0)
                    throw new InvalidOperationException(
                        $"Cannot delete this line: {machines} machine(s) are still assigned. Remove them from the line first.");

                int assignments = await _db.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(1) FROM {ModelAsgTable} WHERE is_active = '1' AND {PadCol("line_id")} = :Id",
                    new { Id = key });
                if (assignments > 0)
                    throw new InvalidOperationException(
                        $"Cannot delete this line: it has {assignments} active model assignment(s). End them first.");

                int cutPaper = await _db.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(1) FROM {CutPaperTable} WHERE {PadCol("LINE_ID")} = :Id",
                    new { Id = key });
                if (cutPaper > 0)
                    throw new InvalidOperationException(
                        "Cannot delete this line: it has cut paper assignments. Release them in Cut Paper Induction first.");

                int rows = await _db.ExecuteAsync(
                    $"DELETE FROM {LineTable} WHERE {PadCol("LINE_ID")} = :Id",
                    new { Id = key });
                if (rows == 0)
                    throw new InvalidOperationException("Line was not found, nothing was deleted.");

                return true;
            });
        }

        // ====================== MACHINE OPERATIONS ======================
        public async Task<IEnumerable<Machine>> GetAvailableMachinesAsync()
        {
            var sql = $@"
SELECT m.MACHINE_ID, m.MACHINE_TAGNO, m.MACHINE_NAME, m.MACHINE_MODEL,
       m.MACHINE_CATEGORY, t.TYPE_NAME, b.BRAND_NAME
FROM {MachineTable} m
LEFT JOIN {TypeTable} t  ON m.TYPE_ID = t.TYPE_ID
LEFT JOIN {BrandTable} b ON m.BRAND_ID = b.BRAND_ID
WHERE {MachineFree}
ORDER BY m.MACHINE_TAGNO";

            var rows = await _db.QueryAsync<dynamic>(sql);
            return rows.Select(r => (Machine)MapMachine(r)).ToList();
        }

        public async Task<IEnumerable<Machine>> GetMachinesAssignedToLineAsync(int lineId)
        {
            var sql = $@"
SELECT m.MACHINE_ID, m.MACHINE_TAGNO, m.MACHINE_NAME, m.MACHINE_MODEL,
       m.MACHINE_CATEGORY, t.TYPE_NAME, b.BRAND_NAME
FROM {MachineTable} m
LEFT JOIN {TypeTable} t  ON m.TYPE_ID = t.TYPE_ID
LEFT JOIN {BrandTable} b ON m.BRAND_ID = b.BRAND_ID
WHERE {MachineAssigned}
  AND {PadCol("m.CURRENT_ID")} = :LineKey
ORDER BY m.MACHINE_TAGNO";

            var rows = await _db.QueryAsync<dynamic>(sql, new { LineKey = PadId(lineId) });
            return rows.Select(r => (Machine)MapMachine(r)).ToList();
        }

        public async Task AssignMachineToLineAsync(int lineId, int machineId)
        {
            string sapLineId = SapIdConverter.ToSap(lineId);
            string sapMachineId = SapIdConverter.ToSap(machineId);

            if (!await ExistsAsync(lineId))
                throw new ArgumentException("Line not found.");

            await _db.InTransactionAsync<bool>(async () =>
            {
                var rows = await _db.ExecuteAsync(
                    $@"UPDATE {MachineTable}
                       SET current_id = :LineId
                       WHERE MACHINE_ID = :MachineId
                         AND COALESCE(TRIM(current_id), '0') = '0'",
                    new { LineId = sapLineId, MachineId = sapMachineId });

                if (rows == 0)
                    throw new InvalidOperationException("Machine is not available.");

                await NewMachineAssignmentRepository.CloseStaleMappingsAsync(_db, sapMachineId);
                return true;
            });
        }

        public async Task RemoveMachineFromLineAsync(int lineId, int machineId)
        {
            string sapMachineId = SapIdConverter.ToSap(machineId);

            await _db.InTransactionAsync<bool>(async () =>
            {
                var rows = await _db.ExecuteAsync(
                    $"UPDATE {MachineTable} SET current_id = NULL WHERE MACHINE_ID = :MachineId AND {PadCol("current_id")} = :LineKey",
                    new { MachineId = sapMachineId, LineKey = PadId(lineId) });

                if (rows == 0)
                    throw new InvalidOperationException("Machine is not assigned to this line.");

                await NewMachineAssignmentRepository.CloseStaleMappingsAsync(_db, sapMachineId);
                return true;
            });
        }

        // ====================== UTILS ======================
        public async Task<int> GetNextLineIdAsync()
        {
            var max = await _db.ExecuteScalarAsync<int?>($"SELECT MAX(TO_NUMBER(LINE_ID)) FROM {LineTable}");
            return (max ?? 0) + 1;
        }

        public async Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetDistinctPlantsAndFloorsAsync()
        {
            var plants = await _db.QueryAsync<string>(
                $"SELECT DISTINCT WERKS FROM {LineTable} WHERE WERKS IS NOT NULL ORDER BY WERKS");
            var floors = await _db.QueryAsync<string>(
                $"SELECT DISTINCT FLOOR_ID FROM {LineTable} WHERE FLOOR_ID IS NOT NULL ORDER BY FLOOR_ID");
            return (plants, floors);
        }

        //private static Machine MapMachine(dynamic row) => new()
        //{
        //    MachineId = SapIdConverter.FromSap((string)row.MACHINE_ID),
        //    MachineTagno = (string)row.MACHINE_TAGNO,
        //    MachineName = (string)row.MACHINE_NAME,
        //    MachineModel = (string)row.MACHINE_MODEL,
        //    MachineCategory = (string)row.MACHINE_CATEGORY,
        //    Brand = row.BRAND_NAME != null ? new MachineBrand { BrandName = (string)row.BRAND_NAME } : null,
        //    Type = row.TYPE_NAME != null ? new MachineType { TypeName = (string)row.TYPE_NAME } : null
        //};
        private static Machine MapMachine(dynamic row) => new()
        {
            MachineId = SapIdConverter.FromSap(Convert.ToString(row.MACHINE_ID)),
            MachineTagno = Convert.ToString(row.MACHINE_TAGNO),
            MachineName = Convert.ToString(row.MACHINE_NAME),
            MachineModel = Convert.ToString(row.MACHINE_MODEL),
            MachineCategory = Convert.ToString(row.MACHINE_CATEGORY),
            Brand = row.BRAND_NAME != null
        ? new MachineBrand { BrandName = Convert.ToString(row.BRAND_NAME) }
        : null,
            Type = row.TYPE_NAME != null
        ? new MachineType { TypeName = Convert.ToString(row.TYPE_NAME) }
        : null
        };
    }
}