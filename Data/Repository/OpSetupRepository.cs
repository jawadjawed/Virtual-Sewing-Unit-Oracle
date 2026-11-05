using System.Data;
using Dapper;
using Sap.Data.Hana;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.OpSetup;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    // ---------------------------------------------------------------------
    // Raw rows (string ids exactly as stored in HANA CHAR columns)
    // ---------------------------------------------------------------------
    public class OpMasterRow
    {
        public string OpMasterId { get; set; } = "";
        public string? OpName { get; set; }
        public decimal? OpSam { get; set; }
        public decimal? OpRate { get; set; }
        public decimal? OperatorReq { get; set; }
        public string? MachineType { get; set; }
        public int ModelUsageCount { get; set; }
    }

    public class ModelOpRow
    {
        public string MdlOpId { get; set; } = "";
        public string ModelMasterId { get; set; } = "";
        public string OpMasterId { get; set; } = "";
        public string? OpName { get; set; }
        public int SeqOrder { get; set; }
        public decimal? OpSam { get; set; }
        public decimal? OpRate { get; set; }
        public decimal? OperatorReq { get; set; }
        public string? MachineType { get; set; }
        public string? IsActive { get; set; }
    }

    public class AsgRow
    {
        public string AsgId { get; set; } = "";
        public string ModelMasterId { get; set; } = "";
        public string? ModelCode { get; set; }
        public string? ModelName { get; set; }
        public string LineId { get; set; } = "";
        public string? LineName { get; set; }
    }

    public class AsgOpRow
    {
        public string AsgId { get; set; } = "";
        public string MdlOpId { get; set; } = "";
        public string OpMasterId { get; set; } = "";
        public string? OpName { get; set; }
        public int SeqOrder { get; set; }
        public decimal? OpSam { get; set; }
        public decimal? OperatorReq { get; set; }
        public string? MachineType { get; set; }
    }

    public class AsgMachineRow
    {
        public string MlomId { get; set; } = "";
        public string AsgId { get; set; } = "";
        public string MdlOpId { get; set; } = "";
        public string MachineId { get; set; } = "";
        public string? MachineTagno { get; set; }
        public string? MachineName { get; set; }
        public decimal? StartDate { get; set; }
    }

    public class AvailableMachineRow
    {
        public string MachineId { get; set; } = "";
        public string? MachineTagno { get; set; }
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
    }

    internal class MachineCheckRow { public string? TypeId { get; set; } public string? LineId { get; set; } public string? Tagno { get; set; } }
    internal class AsgCheckRow { public string? ModelMasterId { get; set; } public string? LineId { get; set; } }
    internal class OpCheckRow { public string? MachineType { get; set; } public string? ModelMasterId { get; set; } }

    // ---------------------------------------------------------------------
    // Repository contract
    // ---------------------------------------------------------------------
    public interface IOpSetupRepository
    {
        // Operation master
        Task<(List<OpMasterRow> Items, int Total)> GetOpMastersPagedAsync(OpMasterFilterDto f);
        Task<OpMasterRow?> GetOpMasterAsync(int id);
        Task<bool> OpMasterNameExistsAsync(string name, int? excludeId);
        Task<int> CreateOpMasterAsync(SaveOpMasterDto dto, string user);
        Task UpdateOpMasterAsync(SaveOpMasterDto dto);
        Task DeleteOpMasterAsync(int id);
        Task<List<MachineTypeLookupDto>> GetMachineTypesAsync();
        Task<List<OpLineLookupDto>> GetLinesAsync();

        // Model operations
        Task<List<ModelOpRow>> GetModelOpsAsync(int modelMasterId);
        Task AddModelOpsAsync(int modelMasterId, IEnumerable<int> opMasterIds, string user);
        Task UpdateModelOpAsync(int mdlOpId, UpdateModelOpDto dto);
        Task SetModelOpActiveAsync(int mdlOpId, bool active);
        Task RemoveModelOpAsync(int mdlOpId);
        Task ReorderModelOpsAsync(int modelMasterId, IList<int> orderedMdlOpIds);

        // Line setup
        Task<List<AsgRow>> GetActiveAssignmentsAsync(int? lineId);
        Task<List<AsgOpRow>> GetAssignmentOperationsAsync(int? lineId);
        Task<List<AsgMachineRow>> GetAssignmentMachinesAsync(int? lineId);
        Task<List<AvailableMachineRow>> GetAvailableMachinesAsync(int asgId, int mdlOpId);
        Task<int> MapMachineAsync(int asgId, int mdlOpId, int machineId);
        Task<string?> GetOpenMappingMachineIdAsync(int mlomId);
        Task ReleaseMachineAsync(int mlomId);
        Task<List<string>> GetOpenMachineIdsForAssignmentAsync(int asgId);
        Task ReleaseAllForAssignmentAsync(int asgId);
        Task<string?> GetOpMasterIdForMachineAsync(int machineId);
    }

    public class OpSetupRepository : IOpSetupRepository
    {
        private readonly SapHanaConnectionFactory _cf;
        private readonly ILogger<OpSetupRepository> _logger;

        // ---- tables ----
        private const string OpMasterT = "ZPP_VS_OP_MASTER";
        private const string ModelOpT = "ZPP_VS_MODL_OP_N";
        private const string OpMachT = "ZPP_VS_MDLOPMACH";
        private const string MachineT = "ZPP_VS_MACHINES";
        private const string LineT = "ZPP_VS_LINE";
        private const string ModelT = "zpp_vs_model";
        // ASSUMPTION: PK column of the model-to-line assignment table. Change if yours differs.
        private const string AsgT = "zpp_vs_model_asg";
        private const string AsgIdCol = "assignment_id";

        private const string Active = "1";
        private const string Inactive = "0";

        static OpSetupRepository()
        {
            SqlMapper.AddTypeHandler(new OpSetupDecimalHandler());
        }

        public OpSetupRepository(SapHanaConnectionFactory cf, ILogger<OpSetupRepository> logger)
        {
            _cf = cf;
            _logger = logger;
        }

        // =============================================================
        // helpers
        // =============================================================
        private static decimal Now() => decimal.Parse(DateTime.Now.ToString("yyyyMMddHHmmss"));

        private static void Id(DynamicParameters p, string name, int v) =>
            p.Add(name, SapIdConverter.ToSap(v), DbType.String, ParameterDirection.Input, 10);

        // HANA stores "unset" decimals as 0, so null is written as 0.
        private static void Dec(DynamicParameters p, string name, decimal? v) =>
            p.Add(name, v ?? 0m, DbType.Decimal);

        private static async Task<int> NextIdAsync(IDbConnection conn, IDbTransaction tx, string table, string col)
        {
            var max = await conn.ExecuteScalarAsync<int?>(
                $"SELECT MAX(CAST({col} AS INTEGER)) FROM {table}", transaction: tx);
            return (max ?? 0) + 1;
        }

        private static bool TypeMatches(string? opTypes, string? machineTypeId)
        {
            if (string.IsNullOrWhiteSpace(opTypes)) return true;
            var mt = (machineTypeId ?? "").Trim();
            return opTypes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                          .Any(t => string.Equals(t, mt, StringComparison.OrdinalIgnoreCase));
        }

        // SQL fragment: machine m.TYPE_ID is inside the comma list om.MACHINE_TYPE (or list is empty)
        private const string TypeMatchSql = @"
            (om.MACHINE_TYPE IS NULL OR RTRIM(om.MACHINE_TYPE) = ''
             OR (',' || REPLACE(RTRIM(om.MACHINE_TYPE), ' ', '') || ',') LIKE ('%,' || RTRIM(m.TYPE_ID) || ',%'))";

        // =============================================================
        // OPERATION MASTER
        // =============================================================
        public async Task<(List<OpMasterRow> Items, int Total)> GetOpMastersPagedAsync(OpMasterFilterDto f)
        {
            var where = new List<string> { "1=1" };
            var p = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(f.SearchTerm))
            {
                where.Add("LOWER(o.OP_NAME) LIKE :search");
                p.Add("search", $"%{f.SearchTerm.Trim().ToLower()}%", DbType.String, ParameterDirection.Input, 4000);
            }
            if (!string.IsNullOrWhiteSpace(f.MachineTypeId))
            {
                where.Add("(',' || REPLACE(RTRIM(o.MACHINE_TYPE), ' ', '') || ',') LIKE :typeLike");
                p.Add("typeLike", $"%,{f.MachineTypeId.Trim()},%", DbType.String, ParameterDirection.Input, 200);
            }
            var whereSql = "WHERE " + string.Join(" AND ", where);

            var total = await _cf.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {OpMasterT} o {whereSql}", p));

            var pageSize = Math.Clamp(f.PageSize, 1, 500);
            var page = Math.Max(f.Page, 1);
            p.Add("pageSize", pageSize, DbType.Int32);
            p.Add("offset", (page - 1) * pageSize, DbType.Int32);

            var sql = $@"
                SELECT o.OP_M_ID AS OpMasterId, o.OP_NAME AS OpName, o.OP_SAM AS OpSam, o.OP_RATE AS OpRate,
                       o.OP_OPERATOR_REQ AS OperatorReq, o.MACHINE_TYPE AS MachineType,
                       (SELECT COUNT(*) FROM {ModelOpT} mo WHERE mo.OP_M_ID = o.OP_M_ID) AS ModelUsageCount
                FROM {OpMasterT} o
                {whereSql}
                ORDER BY o.OP_NAME
                LIMIT :pageSize OFFSET :offset";

            var items = await _cf.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<OpMasterRow>(sql, p)).ToList());

            return (items, total);
        }

        public async Task<OpMasterRow?> GetOpMasterAsync(int id)
        {
            var p = new DynamicParameters(); Id(p, "id", id);
            var sql = $@"
                SELECT o.OP_M_ID AS OpMasterId, o.OP_NAME AS OpName, o.OP_SAM AS OpSam, o.OP_RATE AS OpRate,
                       o.OP_OPERATOR_REQ AS OperatorReq, o.MACHINE_TYPE AS MachineType,
                       (SELECT COUNT(*) FROM {ModelOpT} mo WHERE mo.OP_M_ID = o.OP_M_ID) AS ModelUsageCount
                FROM {OpMasterT} o WHERE o.OP_M_ID = :id";
            return await _cf.WithConnectionAsync(async conn => await conn.QueryFirstOrDefaultAsync<OpMasterRow>(sql, p));
        }

        public async Task<bool> OpMasterNameExistsAsync(string name, int? excludeId)
        {
            var p = new DynamicParameters();
            p.Add("name", name.Trim().ToLower(), DbType.String, ParameterDirection.Input, 100);
            var sql = $"SELECT COUNT(*) FROM {OpMasterT} WHERE LOWER(RTRIM(OP_NAME)) = :name";
            if (excludeId.HasValue) { sql += " AND OP_M_ID <> :excl"; Id(p, "excl", excludeId.Value); }
            return await _cf.WithConnectionAsync(async conn => await conn.ExecuteScalarAsync<int>(sql, p) > 0);
        }

        public async Task<int> CreateOpMasterAsync(SaveOpMasterDto dto, string user)
        {
            return await _cf.WithConnectionAsync(async conn =>
            {
                using var tx = conn.BeginTransaction();
                var newId = await NextIdAsync(conn, tx, OpMasterT, "OP_M_ID");
                var p = new DynamicParameters();
                p.Add("id", newId.ToString(), DbType.String, ParameterDirection.Input, 10);
                p.Add("name", dto.OpName, DbType.String, ParameterDirection.Input, 100);
                Dec(p, "sam", dto.OpSam); Dec(p, "rate", dto.OpRate); Dec(p, "opReq", dto.OperatorReq);
                p.Add("mtype", dto.MachineType ?? "", DbType.String, ParameterDirection.Input, 100);
                p.Add("now", Now(), DbType.Decimal);
                await conn.ExecuteAsync($@"
                    INSERT INTO {OpMasterT} (OP_M_ID, OP_NAME, OP_SAM, OP_RATE, MACHINE_TYPE, CREATED_DATE, OP_OPERATOR_REQ)
                    VALUES (:id, :name, :sam, :rate, :mtype, :now, :opReq)", p, tx);
                tx.Commit();
                return newId;
            });
        }

        public async Task UpdateOpMasterAsync(SaveOpMasterDto dto)
        {
            var p = new DynamicParameters();
            Id(p, "id", dto.OpMasterId);
            p.Add("name", dto.OpName, DbType.String, ParameterDirection.Input, 100);
            Dec(p, "sam", dto.OpSam); Dec(p, "rate", dto.OpRate); Dec(p, "opReq", dto.OperatorReq);
            p.Add("mtype", dto.MachineType ?? "", DbType.String, ParameterDirection.Input, 100);
            var rows = await _cf.WithConnectionAsync(async conn => await conn.ExecuteAsync($@"
                UPDATE {OpMasterT}
                SET OP_NAME = :name, OP_SAM = :sam, OP_RATE = :rate, MACHINE_TYPE = :mtype, OP_OPERATOR_REQ = :opReq
                WHERE OP_M_ID = :id", p));
            if (rows == 0) throw new KeyNotFoundException($"Operation {dto.OpMasterId} not found");
            // NOTE: model-level SAM/rate (ZPP_VS_MODL_OP_N) are copied on add and deliberately NOT overwritten here.
        }

        public async Task DeleteOpMasterAsync(int id)
        {
            var p = new DynamicParameters(); Id(p, "id", id);
            await _cf.WithConnectionAsync(async conn =>
            {
                var used = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {ModelOpT} WHERE OP_M_ID = :id", p);
                if (used > 0)
                    throw new InvalidOperationException("Operation is used in one or more models and cannot be deleted.");
                var rows = await conn.ExecuteAsync($"DELETE FROM {OpMasterT} WHERE OP_M_ID = :id", p);
                if (rows == 0) throw new KeyNotFoundException($"Operation {id} not found");
                return 0;
            });
        }

        // Type list derived from the machines themselves (swap for a type-master table if you have one).
        public async Task<List<MachineTypeLookupDto>> GetMachineTypesAsync()
        {
            var sql = $@"
                SELECT RTRIM(TYPE_ID) AS TypeId, MIN(RTRIM(MACHINE_NAME)) AS TypeName
                FROM {MachineT}
                WHERE TYPE_ID IS NOT NULL AND RTRIM(TYPE_ID) <> ''
                GROUP BY RTRIM(TYPE_ID)
                ORDER BY TypeName";
            return await _cf.WithConnectionAsync(async conn => (await conn.QueryAsync<MachineTypeLookupDto>(sql)).ToList());
        }

        public async Task<List<OpLineLookupDto>> GetLinesAsync()
        {
            var sql = $"SELECT line_id AS LineId, line_name AS LineName FROM {LineT} ORDER BY line_name";
            return await _cf.WithConnectionAsync(async conn =>
            {
                var rows = await conn.QueryAsync<dynamic>(sql);
                return rows.Select(r => new OpLineLookupDto
                {
                    LineId = SapIdConverter.FromSap(((object)r.LINEID)?.ToString()),
                    LineName = ((object)r.LINENAME)?.ToString()?.Trim() ?? ""
                }).ToList();
            });
        }

        // =============================================================
        // MODEL OPERATIONS
        // =============================================================
        public async Task<List<ModelOpRow>> GetModelOpsAsync(int modelMasterId)
        {
            var p = new DynamicParameters(); Id(p, "modelMasterId", modelMasterId);
            var sql = $@"
                SELECT mo.MDL_OP_ID AS MdlOpId, mo.MDL_MSTRID AS ModelMasterId, mo.OP_M_ID AS OpMasterId,
                       om.OP_NAME AS OpName, mo.SEQ_ORDR AS SeqOrder, mo.OP_SAM AS OpSam, mo.OP_RATE AS OpRate,
                       mo.OP_OPERATOR_REQ AS OperatorReq, om.MACHINE_TYPE AS MachineType, mo.IS_ACTIVE AS IsActive
                FROM {ModelOpT} mo
                JOIN {OpMasterT} om ON om.OP_M_ID = mo.OP_M_ID
                WHERE mo.MDL_MSTRID = :modelMasterId
                ORDER BY mo.SEQ_ORDR, mo.MDL_OP_ID";
            return await _cf.WithConnectionAsync(async conn => (await conn.QueryAsync<ModelOpRow>(sql, p)).ToList());
        }

        public async Task AddModelOpsAsync(int modelMasterId, IEnumerable<int> opMasterIds, string user)
        {
            await _cf.WithConnectionAsync(async conn =>
            {
                using var tx = conn.BeginTransaction();

                // serialise concurrent adds on the same model (same trick as the old repository)
                var lp = new DynamicParameters(); Id(lp, "modelMasterId", modelMasterId);
                var locked = await conn.ExecuteAsync(
                    $"UPDATE {ModelT} SET model_code = model_code WHERE model_master_id = :modelMasterId", lp, tx);
                if (locked == 0) throw new KeyNotFoundException($"Model {modelMasterId} not found");

                var seq = await conn.ExecuteScalarAsync<int>(
                    $"SELECT COALESCE(MAX(SEQ_ORDR), 0) + 1 FROM {ModelOpT} WHERE MDL_MSTRID = :modelMasterId", lp, tx);
                var nextId = await NextIdAsync(conn, tx, ModelOpT, "MDL_OP_ID");
                var now = Now();

                foreach (var opId in opMasterIds)
                {
                    var p = new DynamicParameters();
                    p.Add("id", nextId.ToString(), DbType.String, ParameterDirection.Input, 10);
                    Id(p, "modelMasterId", modelMasterId);
                    Id(p, "opMasterId", opId);
                    p.Add("seq", seq, DbType.Int32);
                    p.Add("active", Active, DbType.String, ParameterDirection.Input, 3);
                    p.Add("now", now, DbType.Decimal);
                    p.Add("user", user, DbType.String, ParameterDirection.Input, 10);

                    // SAM / rate / operators are copied from the master and can be overridden per model afterwards
                    var rows = await conn.ExecuteAsync($@"
                        INSERT INTO {ModelOpT}
                            (MDL_OP_ID, MDL_MSTRID, OP_M_ID, SEQ_ORDR, OP_SAM, OP_RATE, OP_OPERATOR_REQ, IS_ACTIVE, CREATED_DATE, USERNAME)
                        SELECT :id, :modelMasterId, OP_M_ID, :seq, OP_SAM, OP_RATE, OP_OPERATOR_REQ, :active, :now, :user
                        FROM {OpMasterT} WHERE OP_M_ID = :opMasterId", p, tx);
                    if (rows == 0) throw new KeyNotFoundException($"Operation {opId} not found");
                    nextId++; seq++;
                }
                tx.Commit();
                return 0;
            });
        }

        public async Task UpdateModelOpAsync(int mdlOpId, UpdateModelOpDto dto)
        {
            var p = new DynamicParameters();
            Id(p, "id", mdlOpId);
            Dec(p, "sam", dto.OpSam); Dec(p, "rate", dto.OpRate); Dec(p, "opReq", dto.OperatorReq);
            var rows = await _cf.WithConnectionAsync(async conn => await conn.ExecuteAsync($@"
                UPDATE {ModelOpT} SET OP_SAM = :sam, OP_RATE = :rate, OP_OPERATOR_REQ = :opReq WHERE MDL_OP_ID = :id", p));
            if (rows == 0) throw new KeyNotFoundException($"Model operation {mdlOpId} not found");
        }

        public async Task SetModelOpActiveAsync(int mdlOpId, bool active)
        {
            var p = new DynamicParameters(); Id(p, "id", mdlOpId);
            p.Add("flag", active ? Active : Inactive, DbType.String, ParameterDirection.Input, 3);
            await _cf.WithConnectionAsync(async conn =>
            {
                if (!active)
                {
                    var open = await conn.ExecuteScalarAsync<int>(
                        $"SELECT COUNT(*) FROM {OpMachT} WHERE MDL_OP_ID = :id AND END_DATE = 0", p);
                    if (open > 0)
                        throw new InvalidOperationException("Release the machines mapped to this operation on the lines first.");
                }
                var rows = await conn.ExecuteAsync($"UPDATE {ModelOpT} SET IS_ACTIVE = :flag WHERE MDL_OP_ID = :id", p);
                if (rows == 0) throw new KeyNotFoundException($"Model operation {mdlOpId} not found");
                return 0;
            });
        }

        public async Task RemoveModelOpAsync(int mdlOpId)
        {
            var p = new DynamicParameters(); Id(p, "id", mdlOpId);
            await _cf.WithConnectionAsync(async conn =>
            {
                var used = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {OpMachT} WHERE MDL_OP_ID = :id", p);
                if (used > 0)
                    throw new InvalidOperationException("This operation has machine history on lines. Deactivate it instead of deleting.");
                var rows = await conn.ExecuteAsync($"DELETE FROM {ModelOpT} WHERE MDL_OP_ID = :id", p);
                if (rows == 0) throw new KeyNotFoundException($"Model operation {mdlOpId} not found");
                return 0;
            });
        }

        public async Task ReorderModelOpsAsync(int modelMasterId, IList<int> orderedMdlOpIds)
        {
            await _cf.WithConnectionAsync(async conn =>
            {
                using var tx = conn.BeginTransaction();
                for (int i = 0; i < orderedMdlOpIds.Count; i++)
                {
                    var p = new DynamicParameters();
                    Id(p, "id", orderedMdlOpIds[i]); Id(p, "modelMasterId", modelMasterId);
                    p.Add("seq", i + 1, DbType.Int32);
                    await conn.ExecuteAsync(
                        $"UPDATE {ModelOpT} SET SEQ_ORDR = :seq WHERE MDL_OP_ID = :id AND MDL_MSTRID = :modelMasterId", p, tx);
                }
                tx.Commit();
                return 0;
            });
        }

        // =============================================================
        // LINE SETUP (assignment -> operations -> machines)
        // =============================================================
        public async Task<List<AsgRow>> GetActiveAssignmentsAsync(int? lineId)
        {
            var p = new DynamicParameters();
            var lineFilter = "";
            if (lineId.HasValue) { lineFilter = " AND a.line_id = :lineId"; Id(p, "lineId", lineId.Value); }
            var sql = $@"
                SELECT a.{AsgIdCol} AS AsgId, a.model_master_id AS ModelMasterId, mm.model_code AS ModelCode,
                       mm.model_name AS ModelName, a.line_id AS LineId, l.line_name AS LineName
                FROM {AsgT} a
                JOIN {ModelT} mm ON mm.model_master_id = a.model_master_id
                JOIN {LineT} l ON l.line_id = a.line_id
                WHERE a.is_active = '1'{lineFilter}
                ORDER BY l.line_name, mm.model_code";
            return await _cf.WithConnectionAsync(async conn => (await conn.QueryAsync<AsgRow>(sql, p)).ToList());
        }

        public async Task<List<AsgOpRow>> GetAssignmentOperationsAsync(int? lineId)
        {
            var p = new DynamicParameters();
            var lineFilter = "";
            if (lineId.HasValue) { lineFilter = " AND a.line_id = :lineId"; Id(p, "lineId", lineId.Value); }
            var sql = $@"
                SELECT a.{AsgIdCol} AS AsgId, mo.MDL_OP_ID AS MdlOpId, mo.OP_M_ID AS OpMasterId, om.OP_NAME AS OpName,
                       mo.SEQ_ORDR AS SeqOrder, mo.OP_SAM AS OpSam, mo.OP_OPERATOR_REQ AS OperatorReq,
                       om.MACHINE_TYPE AS MachineType
                FROM {AsgT} a
                JOIN {ModelOpT} mo ON mo.MDL_MSTRID = a.model_master_id AND mo.IS_ACTIVE = '1'
                JOIN {OpMasterT} om ON om.OP_M_ID = mo.OP_M_ID
                WHERE a.is_active = '1'{lineFilter}
                ORDER BY a.{AsgIdCol}, mo.SEQ_ORDR, mo.MDL_OP_ID";
            return await _cf.WithConnectionAsync(async conn => (await conn.QueryAsync<AsgOpRow>(sql, p)).ToList());
        }

        public async Task<List<AsgMachineRow>> GetAssignmentMachinesAsync(int? lineId)
        {
            var p = new DynamicParameters();
            var lineFilter = "";
            if (lineId.HasValue) { lineFilter = " AND a.line_id = :lineId"; Id(p, "lineId", lineId.Value); }
            var sql = $@"
                SELECT x.MLOM_ID AS MlomId, x.ASG_ID AS AsgId, x.MDL_OP_ID AS MdlOpId, x.MACHINE_ID AS MachineId,
                       m.MACHINE_TAGNO AS MachineTagno, m.MACHINE_NAME AS MachineName, x.START_DATE AS StartDate
                FROM {OpMachT} x
                JOIN {AsgT} a ON a.{AsgIdCol} = x.ASG_ID
                LEFT JOIN {MachineT} m ON m.MACHINE_ID = x.MACHINE_ID
                WHERE x.END_DATE = 0 AND a.is_active = '1'{lineFilter}
                ORDER BY m.MACHINE_TAGNO";
            return await _cf.WithConnectionAsync(async conn => (await conn.QueryAsync<AsgMachineRow>(sql, p)).ToList());
        }

        // Machines on the assignment's line, matching the operation's machine type, not mapped anywhere right now.
        public async Task<List<AvailableMachineRow>> GetAvailableMachinesAsync(int asgId, int mdlOpId)
        {
            var p = new DynamicParameters(); Id(p, "asgId", asgId); Id(p, "mdlOpId", mdlOpId);
            var sql = $@"
                SELECT m.MACHINE_ID AS MachineId, m.MACHINE_TAGNO AS MachineTagno,
                       m.MACHINE_NAME AS MachineName, m.MACHINE_MODEL AS MachineModel
                FROM {MachineT} m
                JOIN {AsgT} a ON a.{AsgIdCol} = :asgId AND RTRIM(m.CURRENT_ID) = RTRIM(a.line_id)
                JOIN {ModelOpT} mo ON mo.MDL_OP_ID = :mdlOpId
                JOIN {OpMasterT} om ON om.OP_M_ID = mo.OP_M_ID
                WHERE {TypeMatchSql}
                  AND NOT EXISTS (SELECT 1 FROM {OpMachT} x WHERE x.MACHINE_ID = m.MACHINE_ID AND x.END_DATE = 0)
                ORDER BY m.MACHINE_TAGNO";
            return await _cf.WithConnectionAsync(async conn => (await conn.QueryAsync<AvailableMachineRow>(sql, p)).ToList());
        }

        public async Task<int> MapMachineAsync(int asgId, int mdlOpId, int machineId)
        {
            return await _cf.WithConnectionAsync(async conn =>
            {
                using var tx = conn.BeginTransaction();

                var pm = new DynamicParameters(); Id(pm, "machineId", machineId);
                // row lock: two users cannot map the same machine at the same moment
                await conn.ExecuteAsync($"UPDATE {MachineT} SET MACHINE_ID = MACHINE_ID WHERE MACHINE_ID = :machineId", pm, tx);

                var m = await conn.QueryFirstOrDefaultAsync<MachineCheckRow>($@"
                    SELECT RTRIM(TYPE_ID) AS TypeId, RTRIM(CURRENT_ID) AS LineId, MACHINE_TAGNO AS Tagno
                    FROM {MachineT} WHERE MACHINE_ID = :machineId", pm, tx);
                if (m == null) throw new KeyNotFoundException($"Machine {machineId} not found");

                var pa = new DynamicParameters(); Id(pa, "asgId", asgId);
                var a = await conn.QueryFirstOrDefaultAsync<AsgCheckRow>($@"
                    SELECT RTRIM(model_master_id) AS ModelMasterId, RTRIM(line_id) AS LineId
                    FROM {AsgT} WHERE {AsgIdCol} = :asgId AND is_active = '1'", pa, tx);
                if (a == null) throw new InvalidOperationException("This model assignment is no longer active.");

                if (!string.Equals(m.LineId, a.LineId, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Machine {m.Tagno} does not belong to this line.");

                var po = new DynamicParameters(); Id(po, "mdlOpId", mdlOpId);
                var o = await conn.QueryFirstOrDefaultAsync<OpCheckRow>($@"
                    SELECT RTRIM(om.MACHINE_TYPE) AS MachineType, RTRIM(mo.MDL_MSTRID) AS ModelMasterId
                    FROM {ModelOpT} mo JOIN {OpMasterT} om ON om.OP_M_ID = mo.OP_M_ID
                    WHERE mo.MDL_OP_ID = :mdlOpId AND mo.IS_ACTIVE = '1'", po, tx);
                if (o == null || !string.Equals(o.ModelMasterId, a.ModelMasterId, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Operation does not belong to the model running on this line.");

                if (!TypeMatches(o.MachineType, m.TypeId))
                    throw new InvalidOperationException($"Machine {m.Tagno} is not of the type required by this operation.");

                var busy = await conn.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(*) FROM {OpMachT} WHERE MACHINE_ID = :machineId AND END_DATE = 0", pm, tx);
                if (busy > 0)
                    throw new InvalidOperationException($"Machine {m.Tagno} is already mapped to another operation.");

                var newId = await NextIdAsync(conn, tx, OpMachT, "MLOM_ID");
                var pi = new DynamicParameters();
                pi.Add("id", newId.ToString(), DbType.String, ParameterDirection.Input, 10);
                Id(pi, "asgId", asgId); Id(pi, "mdlOpId", mdlOpId); Id(pi, "machineId", machineId);
                pi.Add("now", Now(), DbType.Decimal);
                await conn.ExecuteAsync($@"
                    INSERT INTO {OpMachT} (MLOM_ID, ASG_ID, MDL_OP_ID, MACHINE_ID, CREATED_DATE, START_DATE, END_DATE)
                    VALUES (:id, :asgId, :mdlOpId, :machineId, :now, :now, 0)", pi, tx);

                tx.Commit();
                return newId;
            });
        }

        public async Task<string?> GetOpenMappingMachineIdAsync(int mlomId)
        {
            var p = new DynamicParameters(); Id(p, "id", mlomId);
            return await _cf.WithConnectionAsync(async conn => await conn.QueryFirstOrDefaultAsync<string>(
                $"SELECT RTRIM(MACHINE_ID) FROM {OpMachT} WHERE MLOM_ID = :id AND END_DATE = 0", p));
        }

        public async Task ReleaseMachineAsync(int mlomId)
        {
            var p = new DynamicParameters(); Id(p, "id", mlomId); p.Add("now", Now(), DbType.Decimal);
            var rows = await _cf.WithConnectionAsync(async conn => await conn.ExecuteAsync(
                $"UPDATE {OpMachT} SET END_DATE = :now WHERE MLOM_ID = :id AND END_DATE = 0", p));
            if (rows == 0) throw new KeyNotFoundException("Machine mapping not found or already released.");
        }

        public async Task<List<string>> GetOpenMachineIdsForAssignmentAsync(int asgId)
        {
            var p = new DynamicParameters(); Id(p, "asgId", asgId);
            return await _cf.WithConnectionAsync(async conn => (await conn.QueryAsync<string>(
                $"SELECT RTRIM(MACHINE_ID) FROM {OpMachT} WHERE ASG_ID = :asgId AND END_DATE = 0", p)).ToList());
        }

        public async Task ReleaseAllForAssignmentAsync(int asgId)
        {
            var p = new DynamicParameters(); Id(p, "asgId", asgId); p.Add("now", Now(), DbType.Decimal);
            await _cf.WithConnectionAsync(async conn => await conn.ExecuteAsync(
                $"UPDATE {OpMachT} SET END_DATE = :now WHERE ASG_ID = :asgId AND END_DATE = 0", p));
        }

        // Used by the scan flow: which operation (OP_M_ID) does this machine currently serve?
        public async Task<string?> GetOpMasterIdForMachineAsync(int machineId)
        {
            var p = new DynamicParameters(); Id(p, "machineId", machineId);
            return await _cf.WithConnectionAsync(async conn => await conn.QueryFirstOrDefaultAsync<string>($@"
                SELECT RTRIM(mo.OP_M_ID)
                FROM {OpMachT} x JOIN {ModelOpT} mo ON mo.MDL_OP_ID = x.MDL_OP_ID
                WHERE x.MACHINE_ID = :machineId AND x.END_DATE = 0", p));
        }

        private class OpSetupDecimalHandler : SqlMapper.TypeHandler<decimal>
        {
            public override decimal Parse(object value)
            {
                if (value is HanaDecimal hd) return hd.ToDecimal();
                if (value is decimal d) return d;
                if (value is double db && !double.IsNaN(db) && !double.IsInfinity(db)) return (decimal)db;
                if (value is float f && !float.IsNaN(f) && !float.IsInfinity(f)) return (decimal)f;
                if (value is string s && decimal.TryParse(s, out var parsed)) return parsed;
                return Convert.ToDecimal(value);
            }
            public override void SetValue(IDbDataParameter parameter, decimal value) => parameter.Value = value;
        }
    }
}
