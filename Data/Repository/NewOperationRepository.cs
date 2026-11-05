using Dapper;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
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
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<newOperationRepository> _logger;

        public newOperationRepository(SapHanaConnectionFactory connectionFactory, ILogger<newOperationRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        private const string SelectColumns = @"
    o.op_m_id         AS OpMId,
    o.op_name         AS OpName,
    o.op_sam          AS OpSam,
    o.op_rate         AS OpRate,
    o.machine_type    AS MachineType,
    COALESCE(t.type_name, o.machine_type) AS MachineTypeName,
    CASE WHEN o.created_date > 19000101000000
         THEN TO_TIMESTAMP(TO_VARCHAR(CAST(o.created_date AS BIGINT)), 'YYYYMMDDHH24MISS')
         ELSE NULL END AS CreatedDate,
    o.op_operator_req AS OpOperatorReq";

        private const string FromClause = @"
    FROM zpp_vs_op_master o
    LEFT JOIN zpp_vs_machtyp t ON CAST(t.type_id AS NVARCHAR(50)) = TRIM(o.machine_type)";

        public async Task<IEnumerable<NewOperationMaster>> GetAllAsync()
        {
            var sql = $"SELECT {SelectColumns} {FromClause} ORDER BY o.op_name";
            return await _connectionFactory.WithConnectionAsync(conn => conn.QueryAsync<NewOperationMaster>(sql));
        }

        public async Task<NewOperationMaster?> GetByIdAsync(string id)
        {
            var sql = $"SELECT {SelectColumns} {FromClause} WHERE o.op_m_id = :id";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<NewOperationMaster>(sql, new { id }));
        }

        public async Task<NewOperationMaster?> GetByNameAsync(string name)
        {
            var sql = $"SELECT {SelectColumns} {FromClause} WHERE UPPER(TRIM(o.op_name)) = UPPER(TRIM(:name))";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<NewOperationMaster>(sql, new { name }));
        }
        public async Task<IEnumerable<newMachineTypeLookupDto>> GetMachineTypesAsync()
        {
            const string sql = @"
        SELECT CAST(type_id AS NVARCHAR(50)) AS TypeId, type_name AS TypeName
        FROM zpp_vs_machtyp
        ORDER BY type_name";
            return await _connectionFactory.WithConnectionAsync(conn => conn.QueryAsync<newMachineTypeLookupDto>(sql));
        }
        public async Task<NewOperationMaster> CreateAsync(NewOperationMaster operation)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    string newId = await GenerateNextIdAsync("zpp_vs_op_master", "op_m_id", conn, trans);

                    const string sql = @"
                INSERT INTO zpp_vs_op_master
                    (op_m_id, op_name, op_sam, op_rate, machine_type, created_date, op_operator_req)
                VALUES
                    (:id, :name, :sam, :rate, :machineType, :createdDate, :operatorReq)";

                    var now = DateTime.Now;

                    await conn.ExecuteAsync(sql, new
                    {
                        id = newId,
                        name = operation.OpName.Trim(),
                        sam = operation.OpSam,
                        rate = operation.OpRate,
                        machineType = (object?)operation.MachineType?.Trim() ?? DBNull.Value,
                        createdDate = long.Parse(now.ToString("yyyyMMddHHmmss")),
                        operatorReq = operation.OpOperatorReq
                    }, trans);

                    await trans.CommitAsync();

                    operation.OpMId = newId;
                    operation.CreatedDate = now;
                    _logger.LogInformation("Created operation {OpName} with ID {OpMId}", operation.OpName, newId);
                    return operation;
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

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

            var rows = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteAsync(sql, new
                {
                    id = operation.OpMId,
                    name = operation.OpName.Trim(),
                    sam = operation.OpSam,
                    rate = operation.OpRate,
                    machineType = (object?)operation.MachineType?.Trim() ?? DBNull.Value,
                    operatorReq = operation.OpOperatorReq
                }));

            if (rows == 0) throw new KeyNotFoundException($"Operation {operation.OpMId} not found");
        }

        public async Task DeleteAsync(string id)
        {
            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var usage = await GetModelUsageCountInternalAsync(conn, id);
                if (usage > 0)
                    throw new InvalidOperationException(
                        $"Cannot delete operation: it is used by {usage} model operation mapping(s). Remove those first.");

                const string sql = "DELETE FROM zpp_vs_op_master WHERE op_m_id = :id";
                var rows = await conn.ExecuteAsync(sql, new { id });
                if (rows == 0) throw new KeyNotFoundException($"Operation {id} not found");
            });
        }

        public async Task<bool> ExistsAsync(string id)
        {
            const string sql = "SELECT COUNT(*) FROM zpp_vs_op_master WHERE op_m_id = :id";
            var count = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { id }));
            return count > 0;
        }

        public async Task<int> GetModelUsageCountAsync(string id) =>
            await _connectionFactory.WithConnectionAsync(conn => GetModelUsageCountInternalAsync(conn, id));

        private static async Task<int> GetModelUsageCountInternalAsync(IDbConnection conn, string id)
        {
            const string sql = @"
                SELECT COUNT(*) FROM zpp_vs_modl_op_n
                WHERE op_m_id = :id AND UPPER(TRIM(is_active)) IN ('1', 'Y', 'YES')";
            return await conn.ExecuteScalarAsync<int>(sql, new { id });
        }

        private static async Task<string> GenerateNextIdAsync(string table, string column, IDbConnection conn, IDbTransaction? trans = null)
        {
            var sql = $"SELECT COALESCE(MAX(TO_INTEGER({column})), 0) + 1 FROM {table}";
            var next = await conn.ExecuteScalarAsync<long>(sql, transaction: trans);
            return next.ToString();
        }
    }
}
