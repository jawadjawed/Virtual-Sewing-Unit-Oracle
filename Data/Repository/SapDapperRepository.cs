using Dapper;
using Sap.Data.Hana;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    /// <summary>
    /// Dapper-based repository for SAP HANA tables
    /// Implements IRepository<T> for SAP entities
    /// </summary>
    public class SapDapperRepository<T> : IRepository<T> where T : class, new()
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<SapDapperRepository<T>> _logger;

        // Map entity type to SAP table name
        private static readonly Dictionary<Type, string> TableMappings = new()
        {
            { typeof(Machine), "ZPP_VS_MACHINES" },
            { typeof(MachineType), "ZPP_VS_MACHTYP" },
            { typeof(MachineBrand), "ZPP_VS_MACHBRND" },
            { typeof(VirtualSewingLine), "ZPP_VS_LINE" },
            { typeof(Employee), "ZPP_VS_EMPLOYEES" }
        };

        public SapDapperRepository(
            SapHanaConnectionFactory connectionFactory,
            ILogger<SapDapperRepository<T>> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        private string GetTableName()
        {
            if (TableMappings.TryGetValue(typeof(T), out var tableName))
                return tableName;
            throw new InvalidOperationException($"No SAP table mapping for type {typeof(T).Name}");
        }

        private string GetIdColumnName()
        {
            return typeof(T).Name switch
            {
                "Machine" => "MACHINE_ID",
                "MachineType" => "TYPE_ID",
                "MachineBrand" => "BRAND_ID",
                "VirtualSewingLine" => "LINE_ID",
                "Employee" => "EMP_ID",
                _ => "ID"
            };
        }

        public async Task<T?> GetByIdAsync(object id)
        {
            var tableName = GetTableName();
            var idColumn = GetIdColumnName();
            var stringId = SapIdConverter.ToSap(Convert.ToInt32(id));
            var sql = $"SELECT * FROM {tableName} WHERE {idColumn} = @Id";

            return await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.QueryFirstOrDefaultAsync<T>(sql, new { Id = stringId })
            );
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            var tableName = GetTableName();
            var sql = $"SELECT * FROM {tableName}";

            return await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.QueryAsync<T>(sql)
            );
        }

        public async Task<T> AddAsync(T entity)
        {
            // Simplified: Generate ID and insert
            // For production, implement full property mapping
            var tableName = GetTableName();
            var idColumn = GetIdColumnName();
            var newId = $"NEW-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";

            var sql = $"INSERT INTO {tableName} ({idColumn}) VALUES (@Id)";
            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, new { Id = newId })
            );

            _logger.LogInformation("Added {Entity} with ID {Id}", typeof(T).Name, newId);
            return entity;
        }

        public async Task UpdateAsync(T entity)
        {
            // Simplified: Update by ID
            // For production, implement full property mapping
            var tableName = GetTableName();
            var idColumn = GetIdColumnName();
            var idProp = typeof(T).GetProperty("MachineId") ?? typeof(T).GetProperty("TypeId") ?? typeof(T).GetProperty("BrandId");

            if (idProp == null)
                throw new InvalidOperationException($"ID property not found for {typeof(T).Name}");

            var idValue = idProp.GetValue(entity);
            var stringId = SapIdConverter.ToSap(Convert.ToInt32(idValue));

            var sql = $"UPDATE {tableName} SET UPDATED_AT = CURRENT_TIMESTAMP WHERE {idColumn} = @Id";
            var rows = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, new { Id = stringId })
            );

            if (rows == 0)
                throw new KeyNotFoundException($"{typeof(T).Name} with ID {idValue} not found");

            _logger.LogInformation("Updated {Entity} with ID {Id}", typeof(T).Name, idValue);
        }

        public async Task DeleteAsync(T entity)
        {
            var tableName = GetTableName();
            var idColumn = GetIdColumnName();
            var idProp = typeof(T).GetProperty("MachineId") ?? typeof(T).GetProperty("TypeId") ?? typeof(T).GetProperty("BrandId");

            if (idProp == null)
                throw new InvalidOperationException($"ID property not found for {typeof(T).Name}");

            var idValue = idProp.GetValue(entity);
            var stringId = SapIdConverter.ToSap(Convert.ToInt32(idValue));

            var sql = $"DELETE FROM {tableName} WHERE {idColumn} = @Id";
            var rows = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, new { Id = stringId })
            );

            if (rows == 0)
                throw new KeyNotFoundException($"{typeof(T).Name} with ID {idValue} not found");

            _logger.LogInformation("Deleted {Entity} with ID {Id}", typeof(T).Name, idValue);
        }

        public async Task<bool> ExistsAsync(object id)
        {
            var tableName = GetTableName();
            var idColumn = GetIdColumnName();
            var stringId = SapIdConverter.ToSap(Convert.ToInt32(id));
            var sql = $"SELECT COUNT(*) FROM {tableName} WHERE {idColumn} = @Id";

            var count = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(sql, new { Id = stringId })
            );

            return count > 0;
        }

        public IQueryable<T> Query()
        {
            throw new NotSupportedException("Use service-layer methods with raw SQL for complex queries. IQueryable not supported with Dapper.");
        }
    }
}