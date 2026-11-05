using Dapper;
using Sap.Data.Hana;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class MachineTypeService : IMachineTypeService
    {
        private readonly IRepository<MachineType> _repository;
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<MachineTypeService> _logger;

        private const string TypeTable = "ZPP_VS_MACHTYP";
        private const string MachineTable = "ZPP_VS_MACHINES";

        public MachineTypeService(
            IRepository<MachineType> repository,
            SapHanaConnectionFactory connectionFactory,
            ILogger<MachineTypeService> logger)
        {
            _repository = repository;
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        // =====================================================================
        // 🔹 READ OPERATIONS
        // =====================================================================

        public async Task<PagedResult<MachineTypeDto>> GetPagedAsync(MachineTypeFilterDto filter)
        {
            var whereClause = string.Empty;
            var parameters = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                // ✅ SAP HANA: Use :prefix for parameters
                whereClause = "WHERE LOWER(TYPE_NAME) LIKE :searchTerm OR TYPE_ID = :searchId";
                parameters.Add(":searchTerm", $"%{filter.SearchTerm.ToLower()}%", DbType.String, ParameterDirection.Input, 100);
                var searchId = int.TryParse(filter.SearchTerm, out var id) ? id : 0;
                parameters.Add(":searchId", SapIdConverter.ToSap(searchId), DbType.String, ParameterDirection.Input, 50);
            }

            // Get total count
            var countSql = $"SELECT COUNT(*) FROM {TypeTable} {whereClause}";
            var totalCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(countSql, parameters)
            );

            // Pagination with LIMIT/OFFSET (HANA syntax)
            var orderBy = filter.SortColumn?.ToLower() switch
            {
                "id" => filter.SortDesc ? "TYPE_ID DESC" : "TYPE_ID ASC",
                "name" => filter.SortDesc ? "TYPE_NAME DESC" : "TYPE_NAME ASC",
                _ => "TYPE_ID ASC"
            };

            var offset = (filter.Page - 1) * filter.PageSize;

            // ✅ SAP HANA: Use :prefix for pagination parameters
            var sql = $@"
                SELECT TYPE_ID, TYPE_NAME 
                FROM {TypeTable} 
                {whereClause}
                ORDER BY {orderBy}
                LIMIT :pageSize OFFSET :offset";

            parameters.Add(":pageSize", filter.PageSize, DbType.Int32);
            parameters.Add(":offset", offset, DbType.Int32);

            var items = await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, parameters);
                return results.Select(row => new MachineTypeDto(
                    TypeId: SapIdConverter.FromSap(row.TYPE_ID?.ToString()),
                    TypeName: row.TYPE_NAME as string,
                    MachineCount: 0
                )).ToList();
            });

            // Get machine counts for these types
            if (items.Any())
            {
                var typeIds = items.Select(i => i.TypeId).ToList();

                // ✅ SAP HANA: Use :prefix for IN clause parameters
                var inParams = typeIds.Select((id, idx) => $":id{idx}").ToArray();
                var inClause = string.Join(",", inParams);

                var countParams = new DynamicParameters();
                for (int i = 0; i < typeIds.Count; i++)
                {
                    countParams.Add(inParams[i], SapIdConverter.ToSap(typeIds[i]), DbType.String, ParameterDirection.Input, 50);
                }

                var counts = await _connectionFactory.WithConnectionAsync(async conn =>
                {
                    var sql2 = $"SELECT TYPE_ID, COUNT(*) AS CNT FROM {MachineTable} WHERE TYPE_ID IN ({inClause}) GROUP BY TYPE_ID";
                    return await conn.QueryAsync<dynamic>(sql2, countParams);
                });

                var countDict = counts.ToDictionary(
                    r => SapIdConverter.FromSap(r.TYPE_ID?.ToString()),
                    r => Convert.ToInt32(r.CNT)
                );

                items = items.Select(item =>
                {
                    var count = countDict.TryGetValue(item.TypeId, out var c) ? c : 0;
                    return new MachineTypeDto(item.TypeId, item.TypeName, count);
                }).ToList();
            }

            return new PagedResult<MachineTypeDto>(items, totalCount, filter.Page, filter.PageSize);
        }

        public async Task<MachineTypeDto?> GetByIdAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);

            // ✅ SAP HANA: Use :Id parameter syntax
            var sql = $"SELECT TYPE_ID, TYPE_NAME FROM {TypeTable} WHERE TYPE_ID = :Id";
            var param = new DynamicParameters();
            param.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, param);
                if (row == null) return null;

                // Get machine count
                var countSql = $"SELECT COUNT(*) FROM {MachineTable} WHERE TYPE_ID = :TypeId";
                var countParam = new DynamicParameters();
                countParam.Add(":TypeId", stringId, DbType.String, ParameterDirection.Input, 50);

                var machineCount = await conn.ExecuteScalarAsync<int>(countSql, countParam);

                return new MachineTypeDto(
                    TypeId: SapIdConverter.FromSap(row.TYPE_ID?.ToString()),
                    TypeName: row.TYPE_NAME as string,
                    MachineCount: machineCount
                );
            });
        }

        public async Task<IEnumerable<MachineTypeLookupDto>> GetLookupAsync()
        {
            var sql = $"SELECT TYPE_ID, TYPE_NAME FROM {TypeTable} ORDER BY TYPE_NAME";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(r => new MachineTypeLookupDto
                {
                    TypeId = SapIdConverter.FromSap(r.TYPE_ID?.ToString()),
                    TypeName = r.TYPE_NAME as string
                }).ToList();
            });
        }

        // =====================================================================
        // 🔹 WRITE OPERATIONS
        // =====================================================================

        public async Task<MachineTypeDto> CreateAsync(CreateMachineTypeDto dto)
        {
            // ✅ Get max ID from DB, default to 99999 if table is empty, then +1
            var maxIdSql = $"SELECT MAX(CAST(TYPE_ID AS INTEGER)) FROM {TypeTable}";
            var maxId = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int?>(maxIdSql));

            var newId = ((maxId ?? 99999) + 1).ToString(); // 100000, 100001, ...

            var insertSql = $"INSERT INTO {TypeTable} (TYPE_ID, TYPE_NAME) VALUES (:Id, :Name)";
            var insertParam = new DynamicParameters();
            insertParam.Add(":Id", newId, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":Name", dto.TypeName, DbType.String, ParameterDirection.Input, 100);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(insertSql, insertParam, commandTimeout: 30));

            _logger.LogInformation("Created machine type with ID {TypeId}", newId);

            return new MachineTypeDto(
                TypeId: SapIdConverter.FromSap(newId),
                TypeName: dto.TypeName,
                MachineCount: 0
            );
        }

        public async Task<MachineTypeDto> UpdateAsync(UpdateMachineTypeDto dto)
        {
            var stringId = SapIdConverter.ToSap(dto.TypeId);

            // Check exists
            var checkSql = $"SELECT COUNT(*) FROM {TypeTable} WHERE TYPE_ID = :Id";
            var checkParam = new DynamicParameters();
            checkParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            var exists = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(checkSql, checkParam)
            );

            if (exists == 0) throw new KeyNotFoundException($"Machine Type with ID {dto.TypeId} not found");

            // Update with :prefix parameters
            var updateSql = $"UPDATE {TypeTable} SET TYPE_NAME = :Name WHERE TYPE_ID = :Id";
            var updateParam = new DynamicParameters();
            updateParam.Add(":Name", dto.TypeName, DbType.String, ParameterDirection.Input, 100);
            updateParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(updateSql, updateParam, commandTimeout: 30)
            );

            // Get machine count
            var countSql = $"SELECT COUNT(*) FROM {MachineTable} WHERE TYPE_ID = :TypeId";
            var countParam = new DynamicParameters();
            countParam.Add(":TypeId", stringId, DbType.String, ParameterDirection.Input, 50);

            var machineCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(countSql, countParam)
            );

            _logger.LogInformation("Updated machine type ID {TypeId}", dto.TypeId);

            return new MachineTypeDto(dto.TypeId, dto.TypeName, machineCount);
        }

        public async Task DeleteAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);

            // Check exists
            var checkSql = $"SELECT COUNT(*) FROM {TypeTable} WHERE TYPE_ID = :Id";
            var checkParam = new DynamicParameters();
            checkParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            var exists = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(checkSql, checkParam)
            );

            if (exists == 0) throw new KeyNotFoundException($"Machine Type with ID {id} not found");

            // Check for associated machines
            var machineCheckSql = $"SELECT COUNT(*) FROM {MachineTable} WHERE TYPE_ID = :Id";
            var machineCheckParam = new DynamicParameters();
            machineCheckParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            var machineCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(machineCheckSql, machineCheckParam)
            );

            if (machineCount > 0)
                throw new InvalidOperationException($"Cannot delete type with ID {id} - {machineCount} machine(s) are associated with it");

            // Delete with :prefix parameter
            var deleteSql = $"DELETE FROM {TypeTable} WHERE TYPE_ID = :Id";
            var deleteParam = new DynamicParameters();
            deleteParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(deleteSql, deleteParam, commandTimeout: 30)
            );

            _logger.LogInformation("Deleted machine type ID {TypeId}", id);
        }


    }
}