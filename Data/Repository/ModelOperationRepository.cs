using Dapper;
using Microsoft.Extensions.Logging;
using Sap.Data.Hana;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation;
using Virtual_Sweing_Unit_Web_Based.Repositories;
using System.Data;
using System.Text;

public class ModelOperationRepository : IModelOperationRepository
{
    private readonly SapHanaConnectionFactory _connectionFactory;
    private readonly ILogger<ModelOperationRepository> _logger;
    private const int IdStartValue = 100000;

    #region SQL Constants

    private const string BaseSelectQuery = @"
        SELECT 
            m.map_id,
            m.model_master_id,
            mm.model_code,
            mm.model_name,
            m.operation_id,
            COALESCE(o.operation_name, '') AS operation_name,
            o.operation_sam,
            o.operation_rate,
            COALESCE(mb.brand_name || ' - ' || mch.machine_tagno, mch.machine_tagno, 'No Machine') AS machine_name,
            CAST(m.sequence_order AS INTEGER) AS sequence_order,
            m.isactive,
            m.created_date
        FROM zpp_vs_model_op m
        JOIN zpp_vs_model mm ON m.model_master_id = mm.model_master_id
        JOIN zpp_vs_operation o ON m.operation_id = o.operation_id
        LEFT JOIN zpp_vs_machines mch ON o.machine_id = mch.machine_id
        LEFT JOIN zpp_vs_machbrnd mb ON mch.brand_id = mb.brand_id";

    private const string GetByIdQuery = BaseSelectQuery + " WHERE m.map_id = :mapId";

    private const string GetByModelMasterIdQuery = BaseSelectQuery + @"
        WHERE m.model_master_id = :modelMasterId 
          AND m.isactive = '1'
          AND o.machine_status = 'ASSIGNED'
        ORDER BY CAST(m.sequence_order AS INTEGER)";

    private const string GetByOperationIdQuery = BaseSelectQuery + @"
        WHERE m.operation_id = :operationId
        ORDER BY m.created_date DESC";

    private const string InsertQuery = @"
        INSERT INTO zpp_vs_model_op 
            (map_id, model_master_id, operation_id, sequence_order, isactive, created_date)
        VALUES 
            (:mapId, :modelMasterId, :operationId, :sequenceOrder, '1', TO_CHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS'))";

    private const string UpdateSequenceQuery = @"
        UPDATE zpp_vs_model_op 
        SET sequence_order = :sequenceOrder,
            modified_date = TO_CHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')
        WHERE map_id = :mapId";

    private const string ToggleActiveQuery = @"
        UPDATE zpp_vs_model_op 
        SET isactive = CASE WHEN isactive = '1' THEN '0' ELSE '1' END,
            modified_date = TO_CHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')
        WHERE map_id = :mapId";

    private const string DeleteQuery = "DELETE FROM zpp_vs_model_op WHERE map_id = :mapId";

    private const string ExistsQuery = @"
        SELECT COUNT(1) FROM zpp_vs_model_op 
        WHERE model_master_id = :modelMasterId 
          AND operation_id = :operationId 
          AND isactive = '1'";

    private const string GetNextSequenceQuery = @"
        SELECT COALESCE(MAX(CAST(sequence_order AS INTEGER)), 0) + 1 
        FROM zpp_vs_model_op 
        WHERE model_master_id = :modelMasterId AND isactive = '1'";

    private const string GetMaxMapIdQuery = @"
        SELECT COALESCE(MAX(CAST(map_id AS INTEGER)), :startVal) + 1 
        FROM zpp_vs_model_op";

    private const string GetAvailableOperationsQuery = @"
        SELECT 
            o.operation_id AS OperationId, 
            COALESCE(o.operation_name, '') AS OperationName, 
            mb.brand_name AS MachineBrand,
            m.machine_tagno AS MachineTagNo,
            o.machine_status
        FROM zpp_vs_operation o
        LEFT JOIN zpp_vs_machines m ON o.machine_id = m.machine_id
        LEFT JOIN zpp_vs_machbrnd mb ON m.brand_id = mb.brand_id
        WHERE o.machine_status = 'ASSIGNED' 
          AND NOT EXISTS (
            SELECT 1 FROM zpp_vs_model_op mop
            WHERE mop.model_master_id = :modelMasterId
              AND mop.operation_id = o.operation_id
              AND mop.isactive = '1'
        )
        ORDER BY o.operation_name";

    private const string DeleteByModelAndOperationQuery = @"
        DELETE FROM zpp_vs_model_op 
        WHERE model_master_id = :modelMasterId 
          AND operation_id = :operationId 
          AND isactive = '1'";

    private const string SetActiveByOperationQuery = @"
        UPDATE zpp_vs_model_op 
        SET isactive = :isActive,
            modified_date = TO_CHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')
        WHERE model_master_id = :modelMasterId 
          AND operation_id = :operationId";

    private const string UpdateSequenceByOperationQuery = @"
        UPDATE zpp_vs_model_op 
        SET sequence_order = :sequenceOrder,
            modified_date = TO_CHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')
        WHERE model_master_id = :modelMasterId 
          AND operation_id = :operationId 
          AND isactive = '1'
";

    
    private const string LockModelMasterQuery = @"
        UPDATE zpp_vs_model SET model_code = model_code WHERE model_master_id = :modelMasterId";

    #endregion

    static ModelOperationRepository()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new HanaDecimalTypeHandler());
    }

    public ModelOperationRepository(
        SapHanaConnectionFactory connectionFactory,
        ILogger<ModelOperationRepository> logger)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<ModelOperationMappingDto>> GetAllAsync(ModelOperationFilterCriteriaDto? filter)
    {
        var sqlBuilder = new StringBuilder(BaseSelectQuery);
        sqlBuilder.Append(" WHERE 1=1");

        var parameters = new DynamicParameters();

        if (filter?.ModelMasterId.HasValue == true)
        {
            sqlBuilder.Append(" AND m.model_master_id = :modelMasterId");
            parameters.Add("modelMasterId", filter.ModelMasterId.Value, DbType.Int32);
        }

        if (filter?.OperationId.HasValue == true)
        {
            sqlBuilder.Append(" AND m.operation_id = :operationId");
            parameters.Add("operationId", filter.OperationId.Value, DbType.Int32);
        }

        if (filter?.IsActive.HasValue == true)
        {
            sqlBuilder.Append(" AND m.isactive = :isActive");
            parameters.Add("isActive", filter.IsActive.Value ? "1" : "0", DbType.String);
        }

        sqlBuilder.Append(" ORDER BY mm.model_code, CAST(m.sequence_order AS INTEGER), m.created_date");

        return await ExecuteQueryAsync(sqlBuilder.ToString(), parameters);
    }

    public async Task<ModelOperationMappingDto?> GetByIdAsync(int mapId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("mapId", mapId, DbType.Int32);
        return await ExecuteFirstOrDefaultAsync(GetByIdQuery, parameters);
    }

    public async Task<IEnumerable<ModelOperationMappingDto>> GetByModelMasterIdAsync(int modelMasterId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        return await ExecuteQueryAsync(GetByModelMasterIdQuery, parameters);
    }

    public async Task<IEnumerable<ModelOperationMappingDto>> GetByOperationIdAsync(int operationId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("operationId", operationId, DbType.Int32);
        return await ExecuteQueryAsync(GetByOperationIdQuery, parameters);
    }

    public async Task<IEnumerable<AvailableOperationForMappingDto>> GetAvailableOperationsAsync(int modelMasterId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);

        try
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<AvailableOperationForMappingDto>(
                    GetAvailableOperationsQuery,
                    parameters);
                _logger.LogInformation("Found {Count} available operations for model master {ModelMasterId}",
                    results.Count(), modelMasterId);
                return results;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving available operations for model {ModelMasterId}", modelMasterId);
            throw new InvalidOperationException($"Failed to retrieve available operations: {ex.Message}", ex);
        }
    }

    

    #region Command Methods (updated)

    // New transactional create with lock
    public async Task<ModelOperationMappingDto> CreateWithLockAsync(CreateModelOperationMappingDto dto)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));

        return await _connectionFactory.WithConnectionAsync(async conn =>
        {
            using var transaction = conn.BeginTransaction();

            // Lock the parent model row to serialise inserts
            await LockModelMasterAsync(conn, transaction, dto.ModelMasterId);

            // Re-check existence inside the lock
            if (await ExistsInternalAsync(conn, transaction, dto.ModelMasterId, dto.OperationId))
                throw new InvalidOperationException("This operation is already mapped to this model master");

            var newId = await GenerateNextMapIdAsync(conn, transaction);
            int sequenceOrder = dto.SequenceOrder > 0 ? dto.SequenceOrder :
                await GetNextSequenceOrderInternalAsync(conn, dto.ModelMasterId, transaction);

            var parameters = new DynamicParameters();
            parameters.Add("mapId", newId, DbType.Int32);
            parameters.Add("modelMasterId", dto.ModelMasterId, DbType.Int32);
            parameters.Add("operationId", dto.OperationId, DbType.Int32);
            parameters.Add("sequenceOrder", sequenceOrder, DbType.Int32);

            await conn.ExecuteAsync(InsertQuery, parameters, transaction: transaction);

            transaction.Commit();

            var result = await GetByIdAsync(newId);
            return result ?? throw new InvalidOperationException("Failed to retrieve created mapping");
        });
    }

    // New transactional bulk create with lock
    public async Task<bool> CreateBulkWithLockAsync(BulkCreateModelOperationMappingDto dto)
    {
        if (dto == null || !dto.OperationIds?.Any() == true) return false;

        return await _connectionFactory.WithConnectionAsync(async conn =>
        {
            using var transaction = conn.BeginTransaction();

            // Lock the parent model row
            await LockModelMasterAsync(conn, transaction, dto.ModelMasterId);

            // Filter out already existing operations (re-check under lock)
            var newIds = new List<int>();
            foreach (var opId in dto.OperationIds)
            {
                if (!await ExistsInternalAsync(conn, transaction, dto.ModelMasterId, opId))
                    newIds.Add(opId);
            }
            if (newIds.Count == 0)
            {
                transaction.Commit();
                return false;
            }

            int sequenceOrder = await GetNextSequenceOrderInternalAsync(conn, dto.ModelMasterId, transaction);
            var parametersList = new List<DynamicParameters>();

            foreach (var operationId in newIds)
            {
                var newId = await GenerateNextMapIdAsync(conn, transaction);
                var parameters = new DynamicParameters();
                parameters.Add("mapId", newId, DbType.Int32);
                parameters.Add("modelMasterId", dto.ModelMasterId, DbType.Int32);
                parameters.Add("operationId", operationId, DbType.Int32);
                parameters.Add("sequenceOrder", sequenceOrder++, DbType.Int32);
                parametersList.Add(parameters);
            }

            await conn.ExecuteAsync(InsertQuery, parametersList, transaction: transaction);
            transaction.Commit();
            return true;
        });
    }

    // Original CreateAsync kept for backwards compatibility (not used by new UI)
    public async Task<ModelOperationMappingDto> CreateAsync(CreateModelOperationMappingDto dto)
    {
        return await CreateWithLockAsync(dto); // just forward to the locked version
    }

    public async Task<bool> CreateBulkAsync(BulkCreateModelOperationMappingDto dto)
    {
        return await CreateBulkWithLockAsync(dto);
    }

    public async Task UpdateSequenceAsync(int mapId, int sequenceOrder)
    {
        var parameters = new DynamicParameters();
        parameters.Add("mapId", mapId, DbType.Int32);
        parameters.Add("sequenceOrder", sequenceOrder, DbType.Int32);

        var rowsAffected = await ExecuteCommandAsync(UpdateSequenceQuery, parameters);
        if (rowsAffected == 0)
            throw new KeyNotFoundException($"Mapping with ID {mapId} not found");
    }

    public async Task ToggleActiveAsync(int mapId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("mapId", mapId, DbType.Int32);
        var rowsAffected = await ExecuteCommandAsync(ToggleActiveQuery, parameters);
        if (rowsAffected == 0)
            throw new KeyNotFoundException($"Mapping with ID {mapId} not found");
    }

    public async Task DeleteAsync(int mapId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("mapId", mapId, DbType.Int32);
        var rowsAffected = await ExecuteCommandAsync(DeleteQuery, parameters);
        if (rowsAffected == 0)
            throw new KeyNotFoundException($"Mapping with ID {mapId} not found");
    }

    // ========== NEW METHODS ==========

    public async Task DeleteByModelAndOperationAsync(int modelMasterId, int operationId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        parameters.Add("operationId", operationId, DbType.Int32);

        var rowsAffected = await ExecuteCommandAsync(DeleteByModelAndOperationQuery, parameters);
        if (rowsAffected == 0)
            throw new KeyNotFoundException($"Active mapping for model {modelMasterId} and operation {operationId} not found.");
    }

    public async Task SetActiveByOperationAsync(int modelMasterId, int operationId, bool activate)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        parameters.Add("operationId", operationId, DbType.Int32);
        parameters.Add("isActive", activate ? "1" : "0", DbType.String);

        var rows = await ExecuteCommandAsync(SetActiveByOperationQuery, parameters);
        if (rows == 0)
            throw new KeyNotFoundException($"No mapping found for model {modelMasterId}, operation {operationId}");
    }

    public async Task UpdateSequenceByOperationAsync(int modelMasterId, int operationId, int sequenceOrder)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        parameters.Add("operationId", operationId, DbType.Int32);
        parameters.Add("sequenceOrder", sequenceOrder, DbType.Int32);

        await ExecuteCommandAsync(UpdateSequenceByOperationQuery, parameters);
    }

    #endregion

    #region Utility Methods (unchanged except added internal helpers)

    public async Task<bool> ExistsAsync(int modelMasterId, int operationId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        parameters.Add("operationId", operationId, DbType.Int32);

        return await _connectionFactory.WithConnectionAsync(async conn =>
        {
            var count = await conn.ExecuteScalarAsync<int>(ExistsQuery, parameters);
            return count > 0;
        });
    }

    public async Task<int> GetNextSequenceOrderAsync(int modelMasterId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        return await _connectionFactory.WithConnectionAsync(async conn =>
            await conn.ExecuteScalarAsync<int>(GetNextSequenceQuery, parameters));
    }

    #endregion

    #region Private Helper Methods

    private async Task LockModelMasterAsync(IDbConnection conn, IDbTransaction transaction, int modelMasterId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        await conn.ExecuteAsync(LockModelMasterQuery, parameters, transaction);
    }

    private async Task<bool> ExistsInternalAsync(IDbConnection conn, IDbTransaction transaction, int modelMasterId, int operationId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        parameters.Add("operationId", operationId, DbType.Int32);
        var count = await conn.ExecuteScalarAsync<int>(ExistsQuery, parameters, transaction);
        return count > 0;
    }

    private async Task<int> GenerateNextMapIdAsync(IDbConnection conn, IDbTransaction? transaction = null)
    {
        var parameters = new DynamicParameters();
        parameters.Add("startVal", IdStartValue - 1, DbType.Int32);
        return await conn.ExecuteScalarAsync<int>(GetMaxMapIdQuery, parameters, transaction: transaction);
    }

    private async Task<int> GetNextSequenceOrderInternalAsync(
        IDbConnection conn,
        int modelMasterId,
        IDbTransaction transaction)
    {
        var parameters = new DynamicParameters();
        parameters.Add("modelMasterId", modelMasterId, DbType.Int32);
        return await conn.ExecuteScalarAsync<int>(GetNextSequenceQuery, parameters, transaction: transaction);
    }

    private async Task<IEnumerable<ModelOperationMappingDto>> ExecuteQueryAsync(string sql, DynamicParameters parameters)
    {
        return await _connectionFactory.WithConnectionAsync(async conn =>
        {
            try
            {
                var results = await conn.QueryAsync<ModelOperationMappingDto>(sql, parameters);
                return results;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database query error: {Message}", ex.Message);
                throw new InvalidOperationException($"Query failed: {ex.Message}", ex);
            }
        });
    }

    private async Task<ModelOperationMappingDto?> ExecuteFirstOrDefaultAsync(string sql, DynamicParameters parameters)
    {
        return await _connectionFactory.WithConnectionAsync(async conn =>
        {
            try
            {
                var result = await conn.QueryFirstOrDefaultAsync<ModelOperationMappingDto>(sql, parameters);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database query error: {Message}", ex.Message);
                throw new InvalidOperationException($"Query failed: {ex.Message}", ex);
            }
        });
    }

    private async Task<int> ExecuteCommandAsync(string sql, DynamicParameters parameters)
    {
        return await _connectionFactory.WithConnectionAsync(conn =>
            conn.ExecuteAsync(sql, parameters));
    }

    #endregion

    private class HanaDecimalTypeHandler : SqlMapper.TypeHandler<decimal>
    {
        public override decimal Parse(object value)
        {
            if (value is HanaDecimal hanaDec)
                return hanaDec.ToDecimal();
            if (value is decimal dec)
                return dec;
            if (value is double dbl && !double.IsNaN(dbl) && !double.IsInfinity(dbl))
                return (decimal)dbl;
            if (value is float flt && !float.IsNaN(flt) && !float.IsInfinity(flt))
                return (decimal)flt;
            if (value is string str && decimal.TryParse(str, out var parsed))
                return parsed;

            return Convert.ToDecimal(value);
        }

        public override void SetValue(IDbDataParameter parameter, decimal value)
        {
            parameter.Value = value;
        }
    }
}