using Dapper;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class NewModelOperationEnriched
    {
        public string MdlOpId { get; set; } = string.Empty;
        public string MdlMstrId { get; set; } = string.Empty;
        public string? ModelCode { get; set; }
        public string? ModelName { get; set; }
        public string OpMId { get; set; } = string.Empty;
        public string OpName { get; set; } = string.Empty;
        public string? MachineType { get; set; }
        public int SeqOrdr { get; set; }
        public decimal OpSam { get; set; }
        public decimal OpRate { get; set; }
        public decimal OpOperatorReq { get; set; }
        public string IsActive { get; set; } = "1";
        public DateTime? CreatedDate { get; set; }
        public string? Username { get; set; }
        public string? MachineTypeName { get; set; }
    }

    public interface INewModelOperationRepository
    {
        Task<IEnumerable<NewModelOperationEnriched>> GetEnrichedByModelAsync(string mdlMstrId);
        Task<NewModelOperation?> GetByIdAsync(string mdlOpId);
        Task<NewModelOperation> CreateAsync(NewModelOperation modelOperation);
        Task UpdateAsync(NewModelOperation modelOperation);

        /// <summary>Soft delete: IS_ACTIVE = '0'. Blocked when machines are assigned.</summary>
        Task DeleteAsync(string mdlOpId);

        /// <summary>Next SEQ_ORDR for a model (max + 1, starting at 1).</summary>
        Task<int> GetNextSeqAsync(string mdlMstrId);
        Task<bool> ExistsAsync(string mdlOpId);
    }
    public class NewModelOperationRepository : INewModelOperationRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<NewModelOperationRepository> _logger;

        public NewModelOperationRepository(SapHanaConnectionFactory connectionFactory, ILogger<NewModelOperationRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task<IEnumerable<NewModelOperationEnriched>> GetEnrichedByModelAsync(string mdlMstrId)
        {
            const string sql = @"
                SELECT mo.mdl_op_id       AS MdlOpId,
                       mo.mdl_mstrid      AS MdlMstrId,
                       m.model_code       AS ModelCode,
                       m.model_name       AS ModelName,
                       mo.op_m_id         AS OpMId,
                       o.op_name          AS OpName,
                       o.machine_type     AS MachineType,
                       COALESCE(t.type_name, o.machine_type) AS MachineTypeName,
                       mo.seq_ordr        AS SeqOrdr,
                       mo.op_sam          AS OpSam,
                       mo.op_rate         AS OpRate,
                       mo.op_operator_req AS OpOperatorReq,
                       mo.is_active       AS IsActive,
                       CASE WHEN mo.created_date > 19000101000000
                            THEN TO_TIMESTAMP(TO_VARCHAR(CAST(mo.created_date AS BIGINT)), 'YYYYMMDDHH24MISS')
                            ELSE NULL END AS CreatedDate,
                       mo.username        AS Username
                FROM zpp_vs_modl_op_n mo
                JOIN zpp_vs_op_master o ON o.op_m_id = mo.op_m_id
                LEFT JOIN zpp_vs_machtyp t ON CAST(t.type_id AS NVARCHAR(50)) = TRIM(o.machine_type)
                LEFT JOIN zpp_vs_model m ON m.model_master_id = mo.mdl_mstrid
                WHERE mo.mdl_mstrid = :mdlMstrId
                  AND UPPER(TRIM(mo.is_active)) IN ('1', 'Y', 'YES')
                ORDER BY mo.seq_ordr";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<NewModelOperationEnriched>(sql, new { mdlMstrId }));
        }

        public async Task<NewModelOperation?> GetByIdAsync(string mdlOpId)
        {
            const string sql = @"
                SELECT mdl_op_id AS MdlOpId, mdl_mstrid AS MdlMstrId, op_m_id AS OpMId,
                       seq_ordr AS SeqOrdr, op_sam AS OpSam, op_rate AS OpRate,
                       op_operator_req AS OpOperatorReq, is_active AS IsActive,
                       CASE WHEN created_date > 19000101000000
                            THEN TO_TIMESTAMP(TO_VARCHAR(CAST(created_date AS BIGINT)), 'YYYYMMDDHH24MISS')
                            ELSE NULL END AS CreatedDate,
                       username AS Username
                FROM zpp_vs_modl_op_n
                WHERE mdl_op_id = :mdlOpId";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<Models.DTO.NewModelOperation>(sql, new { mdlOpId }));
        }

        public async Task<NewModelOperation> CreateAsync(NewModelOperation mo)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    string newId = await GenerateNextIdAsync("zpp_vs_modl_op_n", "mdl_op_id", conn, trans);

                    const string sql = @"
                        INSERT INTO zpp_vs_modl_op_n
                            (mdl_op_id, mdl_mstrid, op_m_id, seq_ordr, op_sam, op_rate,
                             op_operator_req, is_active, created_date, username)
                        VALUES
                            (:id, :mdlMstrId, :opMId, :seqOrdr, :sam, :rate,
                             :operatorReq, '1', :createdDate, :username)";

                    var now = DateTime.Now;

                    await conn.ExecuteAsync(sql, new
                    {
                        id = newId,
                        mdlMstrId = mo.MdlMstrId,
                        opMId = mo.OpMId,
                        seqOrdr = mo.SeqOrdr,
                        sam = mo.OpSam,
                        rate = mo.OpRate,
                        operatorReq = mo.OpOperatorReq,
                        createdDate = long.Parse(now.ToString("yyyyMMddHHmmss")),
                        username = (object?)mo.Username ?? DBNull.Value
                    }, trans);

                    await trans.CommitAsync();

                    mo.MdlOpId = newId;
                    mo.IsActive = "1";
                    mo.CreatedDate = now;
                    _logger.LogInformation("Mapped operation {OpMId} to model {MdlMstrId} as {MdlOpId} (seq {Seq})",
                        mo.OpMId, mo.MdlMstrId, newId, mo.SeqOrdr);
                    return mo;
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        public async Task UpdateAsync(NewModelOperation mo)
        {
            const string sql = @"
                UPDATE zpp_vs_modl_op_n
                SET seq_ordr        = :seqOrdr,
                    op_sam          = :sam,
                    op_rate         = :rate,
                    op_operator_req = :operatorReq,
                    is_active       = :isActive,
                    username        = :username
                WHERE mdl_op_id = :id";

            var rows = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteAsync(sql, new
                {
                    id = mo.MdlOpId,
                    seqOrdr = mo.SeqOrdr,
                    sam = mo.OpSam,
                    rate = mo.OpRate,
                    operatorReq = mo.OpOperatorReq,
                    isActive = mo.IsActive,
                    username = (object?)mo.Username ?? DBNull.Value
                }));

            if (rows == 0) throw new KeyNotFoundException($"Model operation {mo.MdlOpId} not found");
        }

        //public async Task DeleteAsync(string mdlOpId)
        //{
        //    await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        // Block removal while machines are attached to this mapping
        //        const string machineCheckSql = "SELECT COUNT(*) FROM zpp_vs_mdlopmach WHERE mdl_op_id = :mdlOpId";
        //        var machineCount = await conn.ExecuteScalarAsync<int>(machineCheckSql, new { mdlOpId });
        //        if (machineCount > 0)
        //            throw new InvalidOperationException(
        //                $"Cannot remove operation mapping: {machineCount} machine(s) are assigned to it. Unassign machines first.");

        //        const string sql = @"
        //            UPDATE zpp_vs_modl_op_n
        //            SET is_active = '0'
        //            WHERE mdl_op_id = :mdlOpId AND UPPER(TRIM(is_active)) IN ('1', 'Y', 'YES')";

        //        var rows = await conn.ExecuteAsync(sql, new { mdlOpId });
        //        if (rows == 0) throw new KeyNotFoundException($"Model operation {mdlOpId} not found");
        //    });
        //}
        //public async Task DeleteAsync(string mdlOpId)
        //{
        //    await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        // Block removal while machines are attached to this mapping
        //        const string machineCheckSql = "SELECT COUNT(*) FROM zpp_vs_mdlopmach WHERE mdl_op_id = :mdlOpId";
        //        var machineCount = await conn.ExecuteScalarAsync<int>(machineCheckSql, new { mdlOpId });
        //        if (machineCount > 0)
        //            throw new InvalidOperationException(
        //                $"Cannot remove operation mapping: {machineCount} machine(s) are assigned to it. Unassign machines first.");

        //        const string sql = @"
        //            UPDATE zpp_vs_modl_op_n
        //            SET is_active = '0'
        //            WHERE mdl_op_id = :mdlOpId AND UPPER(TRIM(is_active)) IN ('1', 'Y', 'YES')";

        //        var rows = await conn.ExecuteAsync(sql, new { mdlOpId });
        //        if (rows == 0) throw new KeyNotFoundException($"Model operation {mdlOpId} not found");
        //    });
        //}


      
        private class OperationUsageInfo
        {
            public string ModelName { get; set; }
            public string OperationName { get; set; }
            public string LineName { get; set; }
            public string MachineTagNo { get; set; }
            public string MachineName { get; set; }
        }
        public async Task DeleteAsync(string mdlOpId)
        {
            await _connectionFactory.WithConnectionAsync(async conn =>
            {
              
                const string machineCheckSql = @"
            SELECT
                mdl.model_name AS ModelName,
                op.op_name AS OperationName,
                ln.line_name AS LineName,
                mc.machine_tagno AS MachineTagNo,
                mc.machine_name AS MachineName
            FROM zpp_vs_mdlopmach ma
            INNER JOIN zpp_vs_model_asg ga
                ON ga.assignment_id = ma.asg_id
            INNER JOIN zpp_vs_modl_op_n mo
                ON mo.mdl_op_id = ma.mdl_op_id
            LEFT JOIN zpp_vs_model mdl
                ON mdl.model_master_id = mo.mdl_mstrid
            LEFT JOIN zpp_vs_op_master op
                ON op.op_m_id = mo.op_m_id
            LEFT JOIN zpp_vs_line ln
                ON ln.line_id = ga.line_id
            LEFT JOIN zpp_vs_machines mc
                ON mc.machine_id = ma.machine_id
            WHERE ma.mdl_op_id = :mdlOpId
              AND ga.is_active = '1'
              AND COALESCE(ma.end_date, 0) = 0
            ORDER BY ln.line_name, mc.machine_tagno";

                var assignments = (await conn.QueryAsync<OperationUsageInfo>( machineCheckSql,  new { mdlOpId }  )).ToList();

                if (assignments.Count > 0)
                {
                    var firstAssignment = assignments.First();

                    var modelName = firstAssignment.ModelName ?? "this model";
                    var operationName = firstAssignment.OperationName ?? "this operation";

                    var lineDetails = string.Join(", ", assignments
                            .GroupBy(x => x.LineName ?? "Unknown Line")
                            .Select(g =>
                            {
                                var machines = string.Join( ", ",
                                    g.Select(x =>
                                            !string.IsNullOrWhiteSpace(x.MachineTagNo)
                                                ? x.MachineTagNo
                                                : x.MachineName ?? "Unknown Machine")
                                        .Distinct());

                                return $"{g.Key} (Machine: {machines})";
                            }));

                    throw new InvalidOperationException(
                        $"Cannot delete operation '{operationName}' from model '{modelName}'. " +
                        $"This model is currently running on {lineDetails}. " +
                        $"The operation is assigned to machine(s) on these active line(s). " +
                        $"Please unassign or complete the operation before deleting it.");
                }

                // Soft-delete the model-operation mapping.
                const string deleteSql = @"
                  UPDATE zpp_vs_modl_op_n
                  SET is_active = '0'
                  WHERE mdl_op_id = :mdlOpId
                    AND UPPER(TRIM(is_active)) IN ('1', 'Y', 'YES')";

                var rows = await conn.ExecuteAsync(
                    deleteSql,
                    new { mdlOpId });

                if (rows == 0)
                {
                    throw new KeyNotFoundException(
                        $"Model operation {mdlOpId} not found");
                }
            });
        }

        public async Task<int> GetNextSeqAsync(string mdlMstrId)
        {
            const string sql = @"
                SELECT COALESCE(MAX(seq_ordr), 0) + 1
                FROM zpp_vs_modl_op_n
                WHERE mdl_mstrid = :mdlMstrId";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { mdlMstrId }));
        }

        public async Task<bool> ExistsAsync(string mdlOpId)
        {
            const string sql = "SELECT COUNT(*) FROM zpp_vs_modl_op_n WHERE mdl_op_id = :mdlOpId";
            var count = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { mdlOpId }));
            return count > 0;
        }

        private static async Task<string> GenerateNextIdAsync(string table, string column, IDbConnection conn, IDbTransaction? trans = null)
        {
            var sql = $"SELECT COALESCE(MAX(TO_INTEGER({column})), 0) + 1 FROM {table}";
            var next = await conn.ExecuteScalarAsync<long>(sql, transaction: trans);
            return next.ToString();
        }
    }
}
