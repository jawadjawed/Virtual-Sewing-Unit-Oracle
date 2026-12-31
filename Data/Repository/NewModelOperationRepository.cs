using Dapper;
using Virtual_Sweing_Unit_Web_Based.Helpers;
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

        /// <summary>Removes the mapping. Blocked when machines are currently assigned to it.</summary>
        Task DeleteAsync(string mdlOpId);

        /// <summary>Next SEQ_ORDR for a model (max + 1, starting at 1).</summary>
        Task<int> GetNextSeqAsync(string mdlMstrId);
        Task<bool> ExistsAsync(string mdlOpId);
    }

    public class NewModelOperationRepository : INewModelOperationRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<NewModelOperationRepository> _logger;

        public NewModelOperationRepository(
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<NewModelOperationRepository> logger)
        {
            _db = db;
            _client = client;
            _logger = logger;
        }

        // CREATED_DATE is VARCHAR2: convert only when it is exactly yyyyMMddHHmmss, otherwise NULL (never errors).
        private const string CreatedDateExpr = @"
CASE WHEN REGEXP_LIKE(mo.created_date, '^[0-9]{14}$')
     THEN TO_TIMESTAMP(mo.created_date, 'YYYYMMDDHH24MISS')
     ELSE NULL END";

        // ====================== READS ======================

        public async Task<IEnumerable<NewModelOperationEnriched>> GetEnrichedByModelAsync(string mdlMstrId)
        {
            var sql = $@"
                SELECT TO_CHAR(mo.mdl_op_id)      AS MdlOpId,
                       TO_CHAR(mo.mdl_master_id)  AS MdlMstrId,
                       m.model_code               AS ModelCode,
                       m.model_name               AS ModelName,
                       TO_CHAR(mo.op_m_id)        AS OpMId,
                       o.op_name                  AS OpName,
                       TO_CHAR(o.machine_type)    AS MachineType,
                       COALESCE(t.type_name, TO_CHAR(o.machine_type)) AS MachineTypeName,
                       mo.seq_ordr                AS SeqOrdr,
                       mo.op_sam                  AS OpSam,
                       mo.op_rate                 AS OpRate,
                       mo.op_operator_req         AS OpOperatorReq,
                       '1'                        AS IsActive,
                       {CreatedDateExpr}          AS CreatedDate,
                       mo.eby                     AS Username
                FROM zpp_vs_modl_op_n mo
                JOIN zpp_vs_op_master o ON o.op_m_id = mo.op_m_id
                LEFT JOIN zpp_vs_machtyp t ON TO_CHAR(t.type_id) = TRIM(o.machine_type)
                LEFT JOIN zpp_vs_model m ON m.model_master_id = mo.mdl_master_id
                WHERE mo.mdl_master_id = :mdlMstrId
                ORDER BY mo.seq_ordr";

            return await _db.QueryAsync<NewModelOperationEnriched>(sql, new { mdlMstrId });
        }

        public Task<NewModelOperation?> GetByIdAsync(string mdlOpId)
        {
            var sql = $@"
                SELECT TO_CHAR(mo.mdl_op_id)     AS MdlOpId,
                       TO_CHAR(mo.mdl_master_id) AS MdlMstrId,
                       TO_CHAR(mo.op_m_id)       AS OpMId,
                       mo.seq_ordr               AS SeqOrdr,
                       mo.op_sam                 AS OpSam,
                       mo.op_rate                AS OpRate,
                       mo.op_operator_req        AS OpOperatorReq,
                       '1'                       AS IsActive,
                       {CreatedDateExpr}         AS CreatedDate,
                       mo.eby                    AS Username
                FROM zpp_vs_modl_op_n mo
                WHERE mo.mdl_op_id = :mdlOpId";

            return _db.QueryFirstOrDefaultAsync<NewModelOperation>(sql, new { mdlOpId });
        }

        // ====================== CREATE ======================

        public async Task<NewModelOperation> CreateAsync(NewModelOperation mo)
        {
            var now = DateTime.Now;
            var createdBy = _client.GetEmployeeId();   // EBY
            var createdIp = _client.GetIpAddress();    // EIP

            var newId = await _db.InTransactionAsync(async () =>
            {
                // Exclusive lock until commit so two inserts cannot get the same MAX+1
                // (a sequence is the better long-term fix).
                await _db.ExecuteAsync("LOCK TABLE zpp_vs_modl_op_n IN EXCLUSIVE MODE");
                var id = await GenerateNextIdAsync();

                await _db.ExecuteAsync(@"
                    INSERT INTO zpp_vs_modl_op_n
                        (mdl_op_id, mdl_master_id, op_m_id, seq_ordr, op_sam, op_rate,
                         op_operator_req, created_date, eby, eip)
                    VALUES
                        (:id, :mdlMstrId, :opMId, :seqOrdr, :sam, :rate,
                         :operatorReq, :createdDate, :eby, :eip)",
                    new
                    {
                        id,
                        mdlMstrId = mo.MdlMstrId,
                        opMId = mo.OpMId,
                        seqOrdr = mo.SeqOrdr,
                        sam = mo.OpSam,
                        rate = mo.OpRate,
                        operatorReq = mo.OpOperatorReq,
                        createdDate = now.ToString("yyyyMMddHHmmss"),   // VARCHAR2
                        eby = createdBy,
                        eip = createdIp
                    });

                return id;
            });

            mo.MdlOpId = newId;
            mo.IsActive = "1";
            mo.CreatedDate = now;
            _logger.LogInformation("Mapped operation {OpMId} to model {MdlMstrId} as {MdlOpId} (seq {Seq}) by {By}",
                mo.OpMId, mo.MdlMstrId, newId, mo.SeqOrdr, createdBy);
            return mo;
        }

        // ====================== UPDATE ======================

        public async Task UpdateAsync(NewModelOperation mo)
        {
            const string sql = @"
                UPDATE zpp_vs_modl_op_n
                   SET seq_ordr        = :seqOrdr,
                       op_sam          = :sam,
                       op_rate         = :rate,
                       op_operator_req = :operatorReq,
                       mby             = :mby,
                       mip             = :mip,
                       mdat            = :mdat
                 WHERE mdl_op_id = :id";

            var rows = await _db.ExecuteAsync(sql, new
            {
                seqOrdr = mo.SeqOrdr,
                sam = mo.OpSam,
                rate = mo.OpRate,
                operatorReq = mo.OpOperatorReq,
                mby = _client.GetEmployeeId(),
                mip = _client.GetIpAddress(),
                mdat = DateTime.Now,
                id = mo.MdlOpId
            });

            if (rows == 0) throw new KeyNotFoundException($"Model operation {mo.MdlOpId} not found");
        }

        // ====================== DELETE ======================

        private class OperationUsageInfo
        {
            public string? ModelName { get; set; }
            public string? OperationName { get; set; }
            public string? LineName { get; set; }
            public string? MachineTagNo { get; set; }
            public string? MachineName { get; set; }
        }

        public async Task DeleteAsync(string mdlOpId)
        {
            await _db.InTransactionAsync(async () =>
            {
                // Block removal while machines are attached to this mapping on an active line
                const string machineCheckSql = @"
                    SELECT
                        mdl.model_name   AS ModelName,
                        op.op_name       AS OperationName,
                        ln.line_name     AS LineName,
                        mc.machine_tagno AS MachineTagNo,
                        mc.machine_name  AS MachineName
                    FROM zpp_vs_mdlopmach ma
                    INNER JOIN zpp_vs_model_asg ga ON ga.assignment_id = ma.asg_id
                    INNER JOIN zpp_vs_modl_op_n mo ON mo.mdl_op_id = ma.mdl_op_id
                    LEFT JOIN zpp_vs_model mdl     ON mdl.model_master_id = mo.mdl_master_id
                    LEFT JOIN zpp_vs_op_master op  ON op.op_m_id = mo.op_m_id
                    LEFT JOIN zpp_vs_line ln       ON LTRIM(TRIM(TO_CHAR(ln.line_id)), '0')
                                                    = LTRIM(TRIM(TO_CHAR(ga.line_id)), '0')
                    LEFT JOIN zpp_vs_machines mc   ON mc.machine_id = ma.machine_id
                    WHERE ma.mdl_op_id = :mdlOpId
                      AND ga.is_active = '1'
                      AND COALESCE(ma.end_date, 0) = 0
                    ORDER BY ln.line_name, mc.machine_tagno";

                var assignments = (await _db.QueryAsync<OperationUsageInfo>(machineCheckSql, new { mdlOpId })).ToList();

                if (assignments.Count > 0)
                {
                    var first = assignments[0];
                    var modelName = first.ModelName ?? "this model";
                    var operationName = first.OperationName ?? "this operation";

                    var lineDetails = string.Join(", ", assignments
                        .GroupBy(x => x.LineName ?? "Unknown Line")
                        .Select(g =>
                        {
                            var machines = string.Join(", ", g
                                .Select(x => !string.IsNullOrWhiteSpace(x.MachineTagNo)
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

                var rows = await _db.ExecuteAsync(
                    "DELETE FROM zpp_vs_modl_op_n WHERE mdl_op_id = :mdlOpId", new { mdlOpId });

                if (rows == 0)
                    throw new KeyNotFoundException($"Model operation {mdlOpId} not found");

                return true;
            });
        }

        

        public async Task<int> GetNextSeqAsync(string mdlMstrId)
        {
            const string sql = @"
                SELECT COALESCE(MAX(seq_ordr), 0) + 1
                FROM zpp_vs_modl_op_n
                WHERE mdl_master_id = :mdlMstrId";
            return await _db.ExecuteScalarAsync<int>(sql, new { mdlMstrId });
        }

        public async Task<bool> ExistsAsync(string mdlOpId)
        {
            const string sql = "SELECT COUNT(*) FROM zpp_vs_modl_op_n WHERE mdl_op_id = :mdlOpId";
            return await _db.ExecuteScalarAsync<int>(sql, new { mdlOpId }) > 0;
        }

        private async Task<string> GenerateNextIdAsync()
        {
            var next = await _db.ExecuteScalarAsync<long>(
                "SELECT COALESCE(MAX(TO_NUMBER(mdl_op_id)), 0) + 1 FROM zpp_vs_modl_op_n");
            return next.ToString();
        }
    }
}