using Dapper;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public interface INewOperationRepository
    {
        Task<IEnumerable<NewOperationMaster>> GetAllAsync();
        Task<NewOperationMaster?> GetByIdAsync(string id);
        Task<NewOperationMaster?> GetByNameAsync(string name);
        Task<NewOperationMaster> CreateAsync(NewOperationMaster operation);
        Task UpdateAsync(NewOperationMaster operation);
        Task DeleteAsync(string id);
        Task<bool> ExistsAsync(string id);

        /// <summary>Active model-operation mappings referencing this operation.</summary>
        Task<int> GetModelUsageCountAsync(string id);
        Task<IEnumerable<newMachineTypeLookupDto>> GetMachineTypesAsync();
    }

    public class newOperationRepository : INewOperationRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<newOperationRepository> _logger;

        public newOperationRepository(
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<newOperationRepository> logger)
        {
            _db = db;
            _client = client;
            _logger = logger;
        }

        private const string SelectColumns = @"
    TO_CHAR(o.op_m_id)      AS OpMId,
    o.op_name               AS OpName,
    o.op_sam                AS OpSam,
    o.op_rate               AS OpRate,
    TO_CHAR(o.machine_type) AS MachineType,
    COALESCE(t.type_name, TO_CHAR(o.machine_type)) AS MachineTypeName,
    o.created_date          AS CreatedDate,
    o.op_operator_req       AS OpOperatorReq";
        private const string FromClause = @"
    FROM zpp_vs_op_master o
    LEFT JOIN zpp_vs_machtyp t ON TO_CHAR(t.type_id) = TRIM(o.machine_type)";

        private static long Stamp(DateTime dt) => long.Parse(dt.ToString("yyyyMMddHHmmss"));

        // ====================== READS ======================

        public async Task<IEnumerable<NewOperationMaster>> GetAllAsync()
        {
            var sql = $"SELECT {SelectColumns} {FromClause} ORDER BY o.op_name";
            return await _db.QueryAsync<NewOperationMaster>(sql);
        }

        public Task<NewOperationMaster?> GetByIdAsync(string id)
        {
            var sql = $"SELECT {SelectColumns} {FromClause} WHERE o.op_m_id = :id";
            return _db.QueryFirstOrDefaultAsync<NewOperationMaster>(sql, new { id });
        }

        public Task<NewOperationMaster?> GetByNameAsync(string name)
        {
            var sql = $"SELECT {SelectColumns} {FromClause} WHERE UPPER(TRIM(o.op_name)) = UPPER(TRIM(:name))";
            return _db.QueryFirstOrDefaultAsync<NewOperationMaster>(sql, new { name });
        }

        public async Task<IEnumerable<newMachineTypeLookupDto>> GetMachineTypesAsync()
        {
            const string sql = @"
        SELECT TO_CHAR(type_id) AS TypeId, type_name AS TypeName
        FROM zpp_vs_machtyp
        ORDER BY type_name";
            return await _db.QueryAsync<newMachineTypeLookupDto>(sql);
        }

        // ====================== CREATE ======================

        public async Task<NewOperationMaster> CreateAsync(NewOperationMaster operation)
        {
            var now = DateTime.Now;
            var createdBy = _client.GetEmployeeId();   // EBY
            var createdIp = _client.GetIpAddress();    // EIP

            var newId = await _db.InTransactionAsync(async () =>
            {
                await _db.ExecuteAsync("LOCK TABLE zpp_vs_op_master IN EXCLUSIVE MODE");
                var id = await GenerateNextIdAsync();

                await _db.ExecuteAsync(@"
INSERT INTO zpp_vs_op_master
    (op_m_id, op_name, op_sam, op_rate, machine_type, created_date, op_operator_req,
     eby, eip, edat, status)
VALUES
    (:id, :name, :sam, :rate, :machineType, :createdDate, :operatorReq,
     :eby, :eip, :edat, 'Y')",
    new
    {
        id,
        name = operation.OpName.Trim(),
        sam = operation.OpSam,
        rate = operation.OpRate,
        machineType = operation.MachineType?.Trim(),
        createdDate = now,
        operatorReq = operation.OpOperatorReq,
        eby = createdBy,
        eip = createdIp,
        edat = now
    });

                return id;
            });

            operation.OpMId = newId;
            operation.CreatedDate = now;
            _logger.LogInformation("Created operation {OpName} with ID {OpMId} by {By} from {Ip}",
                operation.OpName, newId, createdBy, createdIp);
            return operation;
        }

        // ====================== UPDATE ======================

        public async Task UpdateAsync(NewOperationMaster operation)
        {
            const string sql = @"
                UPDATE zpp_vs_op_master
                   SET op_name         = :name,
                       op_sam          = :sam,
                       op_rate         = :rate,
                       machine_type    = :machineType,
                       op_operator_req = :operatorReq
                 WHERE op_m_id = :id";

            var rows = await _db.ExecuteAsync(sql, new
            {
                name = operation.OpName.Trim(),
                sam = operation.OpSam,
                rate = operation.OpRate,
                machineType = operation.MachineType?.Trim(),
                operatorReq = operation.OpOperatorReq,
                id = operation.OpMId
            });

            if (rows == 0) throw new KeyNotFoundException($"Operation {operation.OpMId} not found");
        }

        // ====================== DELETE ======================

        public async Task DeleteAsync(string id)
        {
            await _db.InTransactionAsync(async () =>
            {
                var usage = await GetModelUsageCountAsync(id);
                if (usage > 0)
                    throw new InvalidOperationException(
                        $"Cannot delete operation: it is used by {usage} model operation mapping(s). Remove those first.");

                var rows = await _db.ExecuteAsync(
                    "DELETE FROM zpp_vs_op_master WHERE op_m_id = :id", new { id });
                if (rows == 0) throw new KeyNotFoundException($"Operation {id} not found");

                return true;
            });
        }

        // ====================== UTILS ======================

        public async Task<bool> ExistsAsync(string id)
        {
            const string sql = "SELECT COUNT(*) FROM zpp_vs_op_master WHERE op_m_id = :id";
            return await _db.ExecuteScalarAsync<int>(sql, new { id }) > 0;
        }

        // ZPP_VS_MODL_OP_N has no active/status column, so every row counts as a usage.
        public async Task<int> GetModelUsageCountAsync(string id)
        {
            const string sql = "SELECT COUNT(*) FROM zpp_vs_modl_op_n WHERE op_m_id = :id";
            return await _db.ExecuteScalarAsync<int>(sql, new { id });
        }

        private async Task<string> GenerateNextIdAsync()
        {
            var next = await _db.ExecuteScalarAsync<long>(
                "SELECT COALESCE(MAX(TO_NUMBER(op_m_id)), 0) + 1 FROM zpp_vs_op_master");
            return next.ToString();
        }
    }
}