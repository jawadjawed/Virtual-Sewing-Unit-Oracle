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
    public class MachineBrandService : IMachineBrandService
    {
        private readonly IRepository<MachineBrand> _repository;
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<MachineBrandService> _logger;

        private const string BrandTable = "ZPP_VS_MACHBRND";
        private const string MachineTable = "ZPP_VS_MACHINES";

        public MachineBrandService(
            IRepository<MachineBrand> repository,
            SapHanaConnectionFactory connectionFactory,
            ILogger<MachineBrandService> logger)
        {
            _repository = repository;
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        // =====================================================================
        // 🔹 READ OPERATIONS
        // =====================================================================

        public async Task<PagedResult<MachineBrandDto>> GetPagedAsync(MachineBrandFilterDto filter)
        {
            // Load all brands (small dataset - filter in memory)
            var sql = $"SELECT BRAND_ID, BRAND_NAME FROM {BrandTable} ORDER BY BRAND_ID";

            var allBrands = await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(row => new MachineBrandDto(
                    BrandId: SapIdConverter.FromSap(row.BRAND_ID?.ToString()),
                    BrandName: row.BRAND_NAME as string,
                    MachineCount: 0
                )).ToList();
            });

            // Filter in memory (safe for small datasets)
            var query = allBrands.AsQueryable();
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.ToLower();
                query = query.Where(b =>
                    (b.BrandName != null && b.BrandName.ToLower().Contains(term)) ||
                    b.BrandId.ToString().Contains(term));
            }

            // Sort
            query = filter.SortColumn?.ToLower() switch
            {
                "id" => filter.SortDesc ? query.OrderByDescending(b => b.BrandId) : query.OrderBy(b => b.BrandId),
                "name" => filter.SortDesc ? query.OrderByDescending(b => b.BrandName) : query.OrderBy(b => b.BrandName),
                _ => query.OrderBy(b => b.BrandId)
            };

            var total = query.Count();
            var brands = query
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToList();

            // Get machine counts for these brands
            if (brands.Any())
            {
                var brandIds = brands.Select(b => b.BrandId).ToList();

                // ✅ SAP HANA: Use :prefix for IN clause parameters
                var inParams = brandIds.Select((id, idx) => $":id{idx}").ToArray();
                var inClause = string.Join(",", inParams);

                var countParams = new DynamicParameters();
                for (int i = 0; i < brandIds.Count; i++)
                {
                    countParams.Add(inParams[i], SapIdConverter.ToSap(brandIds[i]), DbType.String, ParameterDirection.Input, 50);
                }

                var counts = await _connectionFactory.WithConnectionAsync(async conn =>
                {
                    var sql2 = $"SELECT BRAND_ID, COUNT(*) AS CNT FROM {MachineTable} WHERE BRAND_ID IN ({inClause}) GROUP BY BRAND_ID";
                    return await conn.QueryAsync<dynamic>(sql2, countParams);
                });

                var countDict = counts.ToDictionary(
                    r => SapIdConverter.FromSap(r.BRAND_ID?.ToString()),
                    r => Convert.ToInt32(r.CNT)
                );

                brands = brands.Select(brand =>
                {
                    var count = countDict.TryGetValue(brand.BrandId, out var c) ? c : 0;
                    return new MachineBrandDto(brand.BrandId, brand.BrandName, count);
                }).ToList();
            }

            return new PagedResult<MachineBrandDto>(brands, total, filter.Page, filter.PageSize);
        }

        public async Task<MachineBrandDto?> GetByIdAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);

            // ✅ SAP HANA: Use :Id parameter syntax
            var sql = $"SELECT BRAND_ID, BRAND_NAME FROM {BrandTable} WHERE BRAND_ID = :Id";
            var param = new DynamicParameters();
            param.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, param);
                if (row == null) return null;

                // Get machine count
                var countSql = $"SELECT COUNT(*) FROM {MachineTable} WHERE BRAND_ID = :BrandId";
                var countParam = new DynamicParameters();
                countParam.Add(":BrandId", stringId, DbType.String, ParameterDirection.Input, 50);

                var machineCount = await conn.ExecuteScalarAsync<int>(countSql, countParam);

                return new MachineBrandDto(
                    BrandId: SapIdConverter.FromSap(row.BRAND_ID?.ToString()),
                    BrandName: row.BRAND_NAME as string,
                    MachineCount: machineCount
                );
            });
        }

        public async Task<IEnumerable<MachineBrandLookupDto>> GetLookupAsync()
        {
            var sql = $"SELECT BRAND_ID, BRAND_NAME FROM {BrandTable} ORDER BY BRAND_NAME";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(r => new MachineBrandLookupDto
                {
                    BrandId = SapIdConverter.FromSap(r.BRAND_ID?.ToString()),
                    BrandName = r.BRAND_NAME as string
                }).ToList();
            });
        }

        // =====================================================================
        // 🔹 WRITE OPERATIONS
        // =====================================================================

        public async Task<MachineBrandDto> CreateAsync(CreateMachineBrandDto dto, string request)
        {
            // Check duplicates
            var normalizedName = dto.BrandName?.Trim().ToLower();
            var checkSql = $"SELECT COUNT(*) FROM {BrandTable} WHERE LOWER(BRAND_NAME) = :name";
            var checkParam = new DynamicParameters();
            checkParam.Add(":name", normalizedName, DbType.String, ParameterDirection.Input, 100);

            var exists = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(checkSql, checkParam));

            if (exists > 0)
                throw new InvalidOperationException($"Brand '{dto.BrandName}' already exists");

            // ✅ Get max ID from DB, default to 99999 if table is empty, then +1
            var maxIdSql = $"SELECT MAX(CAST(BRAND_ID AS INTEGER)) FROM {BrandTable}";
            var maxId = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int?>(maxIdSql));

            var newId = ((maxId ?? 99999) + 1).ToString(); // 100000, 100001, ...

            var insertSql = $"INSERT INTO {BrandTable} (BRAND_ID, BRAND_NAME) VALUES (:Id, :Name)";
            var insertParam = new DynamicParameters();
            insertParam.Add(":Id", newId, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":Name", dto.BrandName.Trim(), DbType.String, ParameterDirection.Input, 100);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(insertSql, insertParam, commandTimeout: 30));

            _logger.LogInformation("Created brand with ID {BrandId}", newId);

            return new MachineBrandDto(
                BrandId: SapIdConverter.FromSap(newId),
                BrandName: dto.BrandName.Trim(),
                MachineCount: 0
            );
        }
        public async Task<MachineBrandDto> UpdateAsync(UpdateMachineBrandDto dto)
        {
            var stringId = SapIdConverter.ToSap(dto.BrandId);

            // Check exists
            var checkSql = $"SELECT COUNT(*) FROM {BrandTable} WHERE BRAND_ID = :Id";
            var checkParam = new DynamicParameters();
            checkParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            var exists = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(checkSql, checkParam)
            );

            if (exists == 0) throw new KeyNotFoundException($"Brand {dto.BrandId} not found");

            // Update with :prefix parameters
            var updateSql = $"UPDATE {BrandTable} SET BRAND_NAME = :Name WHERE BRAND_ID = :Id";
            var updateParam = new DynamicParameters();
            updateParam.Add(":Name", dto.BrandName, DbType.String, ParameterDirection.Input, 100);
            updateParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(updateSql, updateParam, commandTimeout: 30)
            );

            // Get machine count
            var countSql = $"SELECT COUNT(*) FROM {MachineTable} WHERE BRAND_ID = :BrandId";
            var countParam = new DynamicParameters();
            countParam.Add(":BrandId", stringId, DbType.String, ParameterDirection.Input, 50);

            var machineCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(countSql, countParam)
            );

            _logger.LogInformation("Updated brand ID {BrandId}", dto.BrandId);

            return new MachineBrandDto(dto.BrandId, dto.BrandName, machineCount);
        }

        public async Task DeleteAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);

            // Check exists
            var checkSql = $"SELECT COUNT(*) FROM {BrandTable} WHERE BRAND_ID = :Id";
            var checkParam = new DynamicParameters();
            checkParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            var exists = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(checkSql, checkParam)
            );

            if (exists == 0) throw new KeyNotFoundException($"Brand {id} not found");

            // Check for associated machines
            var machineCheckSql = $"SELECT COUNT(*) FROM {MachineTable} WHERE BRAND_ID = :Id";
            var machineCheckParam = new DynamicParameters();
            machineCheckParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            var machineCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(machineCheckSql, machineCheckParam)
            );

            if (machineCount > 0)
                throw new InvalidOperationException($"Cannot delete brand with ID {id} - {machineCount} machine(s) are associated with it");

            // Delete with :prefix parameter
            var deleteSql = $"DELETE FROM {BrandTable} WHERE BRAND_ID = :Id";
            var deleteParam = new DynamicParameters();
            deleteParam.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(deleteSql, deleteParam, commandTimeout: 30)
            );

            _logger.LogInformation("Deleted brand ID {BrandId}", id);
        }
    }
}