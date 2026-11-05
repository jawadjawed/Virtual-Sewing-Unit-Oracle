
using Dapper;
using Sap.Data.Hana;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IMachineService
    {
        Task<PagedResult<MachineDto>> GetPagedAsync(MachineFilterDto filter);
        Task<MachineDto?> GetByIdAsync(int id);
        Task<MachineDto?> GetByTagNoAsync(string tagNo);
        Task<MachineDto> CreateAsync(CreateMachineDto dto);
        Task<MachineDto> UpdateAsync(UpdateMachineDto dto);
        Task<MachineValidationResult> ValidateTagNoAsync(string tagNo, int? excludeMachineId = null);
        Task<IEnumerable<MachineDto>> SearchAllAsync(string searchTerm, int? typeId = null, int? brandId = null);
        Task DeleteAsync(int id);
        Task<IEnumerable<MachineLookupDto>> GetLookupAsync();
    }

    public class MachineService : IMachineService
    {
        private readonly IMachineRepository _repository;
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<MachineService> _logger;

        // SAP HANA table names (custom tables start with Z)
        private const string MachineTable = "ZPP_VS_MACHINES";
        private const string TypeTable = "ZPP_VS_MACHTYP";
        private const string BrandTable = "ZPP_VS_MACHBRND";
        private const string LineTable = "ZPP_VS_LINE";

        public MachineService(
            IMachineRepository repository,
            SapHanaConnectionFactory connectionFactory,
            ILogger<MachineService> logger)
        {
            _repository = repository;
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        // 🔹 Helper: Common JOIN clause for machine queries
        private string GetMachineJoins() => $@"
            LEFT JOIN {TypeTable} t ON m.TYPE_ID = t.TYPE_ID
            LEFT JOIN {BrandTable} b ON m.BRAND_ID = b.BRAND_ID
            LEFT JOIN {LineTable} l ON m.current_id = l.LINE_ID";

        // 🔹 Helper: Map Dapper dynamic row to MachineDto
        private MachineDto MapFromDynamic(dynamic row)
        {
            return new MachineDto
            {
                MachineId = SapIdConverter.FromSap(row.MACHINE_ID?.ToString()),
                MachineName = row.MACHINE_NAME as string,
                MachineModel = row.MACHINE_MODEL as string,
                MachineTagno = row.MACHINE_TAGNO as string,
                MachineCategory = row.MACHINE_CATEGORY as string,
                TypeId = SapIdConverter.FromSapNullable(row.TYPE_ID?.ToString()),
                TypeName = row.TYPE_NAME as string,
                BrandId = SapIdConverter.FromSapNullable(row.BRAND_ID?.ToString()),
                BrandName = row.BRAND_NAME as string,
                CurrentLineId = SapIdConverter.FromSapNullable(row.current_id?.ToString()),
                CurrentLineName = row.CURRENT_LINE_NAME as string,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
        }

       
        public async Task<IEnumerable<MachineDto>> SearchAllAsync(string searchTerm, int? typeId = null, int? brandId = null)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return Enumerable.Empty<MachineDto>();

            var searchValue = $"%{searchTerm.Trim().ToLower()}%";

            // Build SQL with unique parameter names for each LIKE condition
            var sql = $@"
        SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO,
               m.MACHINE_CATEGORY, m.TYPE_ID, t.TYPE_NAME, m.BRAND_ID, b.BRAND_NAME,
               m.current_id, l.LINE_NAME as CURRENT_LINE_NAME
        FROM {MachineTable} m
        LEFT JOIN {TypeTable} t ON m.TYPE_ID = t.TYPE_ID
        LEFT JOIN {BrandTable} b ON m.BRAND_ID = b.BRAND_ID
        LEFT JOIN {LineTable} l ON m.current_id = l.LINE_ID
        WHERE (LOWER(m.MACHINE_NAME) LIKE :Search1 
            OR LOWER(m.MACHINE_MODEL) LIKE :Search2 
            OR LOWER(m.MACHINE_TAGNO) LIKE :Search3
            OR LOWER(b.BRAND_NAME) LIKE :Search4
            OR LOWER(t.TYPE_NAME) LIKE :Search5
            OR LOWER(l.LINE_NAME) LIKE :Search6)";

            var parameters = new DynamicParameters();
            parameters.Add(":Search1", searchValue, DbType.String, ParameterDirection.Input, 255);
            parameters.Add(":Search2", searchValue, DbType.String, ParameterDirection.Input, 255);
            parameters.Add(":Search3", searchValue, DbType.String, ParameterDirection.Input, 255);
            parameters.Add(":Search4", searchValue, DbType.String, ParameterDirection.Input, 255);
            parameters.Add(":Search5", searchValue, DbType.String, ParameterDirection.Input, 255);
            parameters.Add(":Search6", searchValue, DbType.String, ParameterDirection.Input, 255);

            if (typeId.HasValue)
            {
                sql += " AND m.TYPE_ID = :TypeId";
                parameters.Add(":TypeId", SapIdConverter.ToSap(typeId.Value), DbType.String, ParameterDirection.Input, 50);
            }

            if (brandId.HasValue)
            {
                sql += " AND m.BRAND_ID = :BrandId";
                parameters.Add(":BrandId", SapIdConverter.ToSap(brandId.Value), DbType.String, ParameterDirection.Input, 50);
            }

            sql += " ORDER BY m.MACHINE_TAGNO";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, parameters);
                return results.Select(MapFromDynamic).ToList();
            });
        }
        public async Task<MachineValidationResult> ValidateTagNoAsync(string tagNo, int? excludeMachineId = null)
        {
            if (string.IsNullOrWhiteSpace(tagNo))
                return new() { IsValid = false, ErrorMessage = "Machine Tag No is required" };

            if (!Regex.IsMatch(tagNo, @"^[a-zA-Z0-9\s\-_]+$"))
                return new() { IsValid = false, ErrorMessage = "Machine Tag No contains invalid characters" };

            var existing = await _repository.GetByTagNoNormalizedAsync(tagNo);
            if (existing != null)
            {
                if (excludeMachineId.HasValue && SapIdConverter.Equals(excludeMachineId.Value, existing.MachineId))
                    return new() { IsValid = true };

                return new()
                {
                    IsValid = false,
                    Exists = true,
                    ErrorMessage = $"Machine Tag No '{tagNo}' already exists",
                    ExistingMachine = MapToDto(existing)
                };
            }

            return new() { IsValid = true };
        }

        public async Task<IEnumerable<MachineLookupDto>> GetLookupAsync()
        {
            // ✅ SAP HANA: Use COALESCE instead of Oracle's NVL
            var sql = $@"
                SELECT MACHINE_ID,
                       COALESCE(MACHINE_TAGNO, 'NO-TAG') || ' - ' || 
                       COALESCE(MACHINE_NAME, 'NO-NAME') || 
                       CASE WHEN MACHINE_MODEL IS NOT NULL THEN ' (' || MACHINE_MODEL || ')' ELSE '' END as DISPLAY_NAME
                FROM {MachineTable} ORDER BY MACHINE_TAGNO";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<(string Id, string Name)>(sql);
                return results.Select(r => new MachineLookupDto(
                    SapIdConverter.FromSap(r.Id),
                    r.Name
                )).ToList();
            });
        }

        public async Task<MachineDto?> GetByTagNoAsync(string tagNo)
        {
            var sql = $@"
                SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO,
                       m.MACHINE_CATEGORY, m.TYPE_ID, t.TYPE_NAME, m.BRAND_ID, b.BRAND_NAME,
                       m.current_id, l.LINE_NAME as CURRENT_LINE_NAME
                FROM {MachineTable} m {GetMachineJoins()} WHERE m.MACHINE_TAGNO = :TagNo";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, new { TagNo = tagNo });
                return row == null ? null : MapFromDynamic(row);
            });
        }

        //public async Task<PagedResult<MachineDto>> GetPagedAsync(MachineFilterDto filter)
        //{
        //    var pageSize = Math.Min(filter.PageSize,10000);
        //    var page = Math.Max(filter.Page, 1);
        //    var offset = (page - 1) * pageSize;

        //    var where = new List<string>();
        //    var param = new DynamicParameters();

        //    // ✅ SAP HANA: Use :ParamName syntax
        //    if (filter.TypeId.HasValue) { where.Add("m.TYPE_ID = :TypeId"); param.Add(":TypeId", SapIdConverter.ToSap(filter.TypeId.Value), DbType.String, ParameterDirection.Input, 50); }
        //    if (filter.BrandId.HasValue) { where.Add("m.BRAND_ID = :BrandId"); param.Add(":BrandId", SapIdConverter.ToSap(filter.BrandId.Value), DbType.String, ParameterDirection.Input, 50); }
        //    if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        //    {
        //        var search = $"%{filter.SearchTerm.Trim().ToLower()}%";
        //        where.Add("(LOWER(m.MACHINE_NAME) LIKE :S1 OR LOWER(m.MACHINE_MODEL) LIKE :S2 OR LOWER(m.MACHINE_TAGNO) LIKE :S3)");
        //        param.Add(":S1", search, DbType.String, ParameterDirection.Input, 255);
        //        param.Add(":S2", search, DbType.String, ParameterDirection.Input, 255);
        //        param.Add(":S3", search, DbType.String, ParameterDirection.Input, 255);
        //    }

        //    var whereClause = where.Any() ? "WHERE " + string.Join(" AND ", where) : string.Empty;
        //    param.Add(":Offset", offset, DbType.Int32);
        //    param.Add(":Limit", offset + pageSize, DbType.Int32);

        //    // ✅ SAP HANA supports ROW_NUMBER() window function for pagination
        //    var sql = $@"
        //        WITH filtered AS (
        //            SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO,
        //                   m.MACHINE_CATEGORY, m.TYPE_ID, t.TYPE_NAME, m.BRAND_ID, b.BRAND_NAME,
        //                   m.current_id, l.LINE_NAME as CURRENT_LINE_NAME,
        //                   ROW_NUMBER() OVER (ORDER BY m.MACHINE_ID DESC) as rn,
        //                   COUNT(*) OVER () as total
        //            FROM {MachineTable} m {GetMachineJoins()} {whereClause}
        //        )
        //        SELECT * FROM filtered WHERE rn > :Offset AND rn <= :Limit ORDER BY rn";

        //    return await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        var rows = await conn.QueryAsync<dynamic>(sql, param);
        //        var items = rows.Select(MapFromDynamic).ToList();
        //        var total = items.Any() ? Convert.ToInt32(rows.First().total) : 0;
        //        return new PagedResult<MachineDto>(items, total, page, pageSize);
        //    });
        //}
        public async Task<PagedResult<MachineDto>> GetPagedAsync(MachineFilterDto filter)
        {
            var pageSize = Math.Min(Math.Max(filter.PageSize, 1), 10000);
            var page = Math.Max(filter.Page, 1);

            var where = new List<string>();
            var param = new DynamicParameters();

            // ✅ SAP HANA: Use :ParamName syntax
            if (filter.TypeId.HasValue)
            {
                where.Add("m.TYPE_ID = :TypeId");
                param.Add(":TypeId", SapIdConverter.ToSap(filter.TypeId.Value), DbType.String, ParameterDirection.Input, 50);
            }
            if (filter.BrandId.HasValue)
            {
                where.Add("m.BRAND_ID = :BrandId");
                param.Add(":BrandId", SapIdConverter.ToSap(filter.BrandId.Value), DbType.String, ParameterDirection.Input, 50);
            }
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var search = $"%{filter.SearchTerm.Trim().ToLower()}%";
                where.Add("(LOWER(m.MACHINE_NAME) LIKE :S1 OR LOWER(m.MACHINE_MODEL) LIKE :S2 OR LOWER(m.MACHINE_TAGNO) LIKE :S3)");
                param.Add(":S1", search, DbType.String, ParameterDirection.Input, 255);
                param.Add(":S2", search, DbType.String, ParameterDirection.Input, 255);
                param.Add(":S3", search, DbType.String, ParameterDirection.Input, 255);
            }

            var whereClause = where.Any() ? "WHERE " + string.Join(" AND ", where) : string.Empty;

            // =====================================================================
            // ✅ FIX #1: Independent COUNT query — never affected by whether the
            // current page's row slice happens to be empty.
            // =====================================================================
            var countSql = $@"
        SELECT COUNT(*) 
        FROM {MachineTable} m {GetMachineJoins()} {whereClause}";

            var total = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(countSql, param));

            // =====================================================================
            // ✅ FIX #2: Clamp requested page to the last valid page instead of
            // silently returning an empty result set (e.g. after a filter change
            // shrinks the result set while the client is still on a later page).
            // =====================================================================
            var totalPages = total > 0 ? (int)Math.Ceiling((double)total / pageSize) : 0;
            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var offset = (page - 1) * pageSize;

            // If there's nothing to return at all, skip the data query entirely.
            if (total == 0)
            {
                return new PagedResult<MachineDto>(new List<MachineDto>(), 0, page, pageSize);
            }

            param.Add(":Offset", offset, DbType.Int32);
            param.Add(":Limit", offset + pageSize, DbType.Int32);

           
            var sql = $@"
        WITH filtered AS (
            SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO,
                   m.MACHINE_CATEGORY, m.TYPE_ID, t.TYPE_NAME, m.BRAND_ID, b.BRAND_NAME,
                   m.current_id, l.LINE_NAME as CURRENT_LINE_NAME,
                   ROW_NUMBER() OVER (ORDER BY m.MACHINE_ID DESC) as rn
            FROM {MachineTable} m {GetMachineJoins()} {whereClause}
        )
        SELECT * FROM filtered WHERE rn > :Offset AND rn <= :Limit ORDER BY rn";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var rows = await conn.QueryAsync<dynamic>(sql, param);
                var items = rows.Select(MapFromDynamic).ToList();
                return new PagedResult<MachineDto>(items, total, page, pageSize);
            });
        }
        public async Task<MachineDto?> GetByIdAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);
            var sql = $@"
                SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO,
                       m.MACHINE_CATEGORY, m.TYPE_ID, t.TYPE_NAME, m.BRAND_ID, b.BRAND_NAME,
                       m.current_id, l.LINE_NAME as CURRENT_LINE_NAME
                FROM {MachineTable} m {GetMachineJoins()} WHERE m.MACHINE_ID = :Id";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, new { Id = stringId });
                return row == null ? null : MapFromDynamic(row);
            });
        }

        // =====================================================================
        // 🔹 WRITE OPERATIONS (CREATE, UPDATE, DELETE)
        // =====================================================================

        public async Task<MachineDto> CreateAsync(CreateMachineDto dto)
        {
            // ✅ Get max ID from DB, default to 99999 if table is empty, then +1
            var maxIdSql = $"SELECT MAX(CAST(MACHINE_ID AS INTEGER)) FROM {MachineTable}";
            var maxId = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int?>(maxIdSql));

            var newId = ((maxId ?? 99999) + 1).ToString(); // 100000, 100001, ...

            var sql = $@"INSERT INTO {MachineTable} (MACHINE_ID, MACHINE_NAME, MACHINE_MODEL, MACHINE_TAGNO, MACHINE_CATEGORY, TYPE_ID, BRAND_ID)
                 VALUES (:Id, :Name, :Model, :TagNo, :Category, :TypeId, :BrandId)";

            var param = new DynamicParameters();
            param.Add(":Id", newId, DbType.String, ParameterDirection.Input, 10);
            param.Add(":Name", dto.MachineName, DbType.String, ParameterDirection.Input, 100);
            param.Add(":Model", dto.MachineModel ?? (object)DBNull.Value, DbType.String, ParameterDirection.Input, 100);
            param.Add(":TagNo", dto.MachineTagno ?? (object)DBNull.Value, DbType.String, ParameterDirection.Input, 100);
            param.Add(":Category", dto.MachineCategory ?? "MANUAL", DbType.String, ParameterDirection.Input, 50);
            param.Add(":TypeId", dto.TypeId.HasValue ? SapIdConverter.ToSap(dto.TypeId.Value) : (object)DBNull.Value, DbType.String, ParameterDirection.Input, 10);
            param.Add(":BrandId", dto.BrandId.HasValue ? SapIdConverter.ToSap(dto.BrandId.Value) : (object)DBNull.Value, DbType.String, ParameterDirection.Input, 10);
            param.Add(":CurrentId", "0", DbType.String, ParameterDirection.Input, 10);
            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, param, commandTimeout: 30));

            _logger.LogInformation("Created machine with ID {MachineId}", newId);

            return await GetByIdAsync(SapIdConverter.FromSap(newId))
                ?? throw new InvalidOperationException("Failed to retrieve created machine");
        }
        public async Task<MachineDto> UpdateAsync(UpdateMachineDto dto)
        {
            var stringId = SapIdConverter.ToSap(dto.MachineId);

            // Check if record exists
            var exists = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(*) FROM {MachineTable} WHERE MACHINE_ID = :Id",
                    new { Id = stringId })
            );

            if (exists == 0) throw new KeyNotFoundException($"Machine {dto.MachineId} not found");

            // ✅ SAP HANA: Use :ParamName syntax in UPDATE
            var sql = $@"UPDATE {MachineTable} SET MACHINE_NAME = :Name, MACHINE_MODEL = :Model, 
                         MACHINE_TAGNO = :TagNo, MACHINE_CATEGORY = :Category, TYPE_ID = :TypeId, BRAND_ID = :BrandId
                         WHERE MACHINE_ID = :Id";

            var param = new DynamicParameters();
            param.Add(":Name", dto.MachineName ?? (object)DBNull.Value, DbType.String, ParameterDirection.Input, 100);
            param.Add(":Model", dto.MachineModel ?? (object)DBNull.Value, DbType.String, ParameterDirection.Input, 100);
            param.Add(":TagNo", dto.MachineTagno ?? (object)DBNull.Value, DbType.String, ParameterDirection.Input, 100);
            param.Add(":Category", dto.MachineCategory ?? "MANUAL", DbType.String, ParameterDirection.Input, 50);
            param.Add(":TypeId", dto.TypeId.HasValue ? SapIdConverter.ToSap(dto.TypeId.Value) : (object)DBNull.Value, DbType.String, ParameterDirection.Input, 50);
            param.Add(":BrandId", dto.BrandId.HasValue ? SapIdConverter.ToSap(dto.BrandId.Value) : (object)DBNull.Value, DbType.String, ParameterDirection.Input, 50);
            param.Add(":Id", stringId, DbType.String, ParameterDirection.Input, 50);

            var rows = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, param, commandTimeout: 30)
            );

            if (rows == 0) throw new InvalidOperationException("Update failed - no rows affected");

            _logger.LogInformation("Updated machine {MachineId}", dto.MachineId);
            return await GetByIdAsync(dto.MachineId) ?? throw new InvalidOperationException("Failed to retrieve updated machine");
        }

        public async Task DeleteAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);
            var sql = $"DELETE FROM {MachineTable} WHERE MACHINE_ID = :Id";

            var rows = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, new { Id = stringId }, commandTimeout: 30)
            );

            if (rows == 0) throw new KeyNotFoundException($"Machine {id} not found");
            _logger.LogInformation("Deleted machine {MachineId}", id);
        }

        // =====================================================================
        // 🔹 HELPERS
        // =====================================================================

        private MachineDto MapToDto(Machine machine) => new()
        {
            MachineId = machine.MachineId,
            MachineName = machine.MachineName,
            MachineModel = machine.MachineModel,
            MachineTagno = machine.MachineTagno,
            MachineCategory = machine.MachineCategory,
            CurrentLineId = machine.CurrentLineId,
            BrandId = machine.BrandId,
            TypeId = machine.TypeId
        };
    }
}