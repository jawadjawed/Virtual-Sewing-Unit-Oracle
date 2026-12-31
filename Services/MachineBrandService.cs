using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class MachineBrandService : IMachineBrandService
    {
        private const string BrandTable = "ZPP_VS_MACHBRND";
        private const string MachineTable = "ZPP_VS_MACHINES";
        private const int FirstBrandId = 100000;

        private const string SelectBrand = $@"
            SELECT b.brand_id AS BrandId,
                   b.brand_name AS BrandName,
                   b.edate AS CreatedDate,
                   b.mdate AS ModifiedDate,
                   (SELECT COUNT(*) FROM {MachineTable} m WHERE m.brand_id = b.brand_id) AS MachineCount
              FROM {BrandTable} b";

        private readonly IApplicationDbContext _db;
        private readonly ILogger<MachineBrandService> _logger;

        public MachineBrandService(IApplicationDbContext db, ILogger<MachineBrandService> logger)
        {
            _db = db;
            _logger = logger;
        }

        private sealed class BrandRow
        {
            public int BrandId { get; set; }
            public string? BrandName { get; set; }
            public int MachineCount { get; set; }
            public DateTime? CreatedDate { get; set; }
            public DateTime? ModifiedDate { get; set; }

            public MachineBrandDto ToDto() => new(BrandId, BrandName, MachineCount, CreatedDate, ModifiedDate);
        }

        // ===================== READ =====================

        public async Task<PagedResult<MachineBrandDto>> GetPagedAsync(MachineBrandFilterDto filter)
        {
            var page = Math.Max(filter.Page, 1);
            var pageSize = Math.Clamp(filter.PageSize, 1, 1000);
            var search = filter.SearchTerm?.Trim();

            var where = string.IsNullOrEmpty(search)
                ? string.Empty
                : @" WHERE LOWER(b.brand_name) LIKE :Term ESCAPE '\'
                        OR TO_CHAR(b.brand_id) LIKE :Term ESCAPE '\'";

            // Whitelisted ORDER BY
            var column = filter.SortColumn?.ToLowerInvariant() switch
            {
                "name" => "b.brand_name",
                "count" => "MachineCount",
                "created" => "b.edate",
                "modified" => "b.mdate",
                _ => "b.brand_id"
            };
            var direction = filter.SortDesc ? "DESC" : "ASC";

            var param = new
            {
                Term = $"%{EscapeLike(search?.ToLowerInvariant() ?? string.Empty)}%",
                RowOffset = (page - 1) * pageSize,
                PageSize = pageSize
            };

            var total = await _db.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {BrandTable} b{where}", param);

            var rows = await _db.QueryAsync<BrandRow>(
                $"{SelectBrand}{where} ORDER BY {column} {direction} NULLS LAST, b.brand_id " +
                "OFFSET :RowOffset ROWS FETCH NEXT :PageSize ROWS ONLY",
                param);

            var items = rows.Select(r => r.ToDto()).ToList();
            return new PagedResult<MachineBrandDto>(items, total, page, pageSize);
        }

        public async Task<MachineBrandDto?> GetByIdAsync(int id)
        {
            var row = await _db.QueryFirstOrDefaultAsync<BrandRow>(
                $"{SelectBrand} WHERE b.brand_id = :Id", new { Id = id });
            return row?.ToDto();
        }

        public async Task<IEnumerable<MachineBrandLookupDto>> GetLookupAsync() =>
            await _db.QueryAsync<MachineBrandLookupDto>(
                $"SELECT brand_id AS BrandId, brand_name AS BrandName FROM {BrandTable} ORDER BY brand_name");

        // ===================== WRITE =====================

        public async Task<MachineBrandDto> CreateAsync(CreateMachineBrandDto dto, string? requestId)
        {
            var name = dto.BrandName.Trim();

            var newId = await _db.InTransactionAsync(async () =>
            {
                // Lock first, so the duplicate check and MAX+1 are both safe
                await LockBrandTableAsync();
                await EnsureNameIsFreeAsync(name);

                var id = await _db.ExecuteScalarAsync<int>(
                    $"SELECT NVL(MAX(brand_id), :Seed) + 1 FROM {BrandTable}",
                    new { Seed = FirstBrandId - 1 });

                await _db.ExecuteAsync(
                    $"INSERT INTO {BrandTable} (brand_id, brand_name, edate) VALUES (:Id, :Name, SYSDATE)",
                    new { Id = id, Name = name });

                return id;
            });

            _logger.LogInformation("Created brand {BrandId} (request {RequestId})", newId, requestId);
            return (await GetByIdAsync(newId))!;
        }

        public async Task<MachineBrandDto> UpdateAsync(UpdateMachineBrandDto dto)
        {
            var name = dto.BrandName.Trim();

            await _db.InTransactionAsync(async () =>
            {
                await LockBrandTableAsync();
                await EnsureNameIsFreeAsync(name, dto.BrandId);

                var affected = await _db.ExecuteAsync(
                    $"UPDATE {BrandTable} SET brand_name = :Name, mdate = SYSDATE WHERE brand_id = :Id",
                    new { Name = name, Id = dto.BrandId });

                if (affected == 0)
                    throw new KeyNotFoundException($"Brand {dto.BrandId} not found");

                return affected;
            });

            _logger.LogInformation("Updated brand {BrandId}", dto.BrandId);
            return (await GetByIdAsync(dto.BrandId))!;
        }

        public async Task DeleteAsync(int id)
        {
            var affected = await _db.ExecuteAsync(
                $@"DELETE FROM {BrandTable}
                    WHERE brand_id = :Id
                      AND NOT EXISTS (SELECT 1 FROM {MachineTable} m WHERE m.brand_id = :Id)",
                new { Id = id });

            if (affected == 0)
            {
                var existing = await GetByIdAsync(id)
                    ?? throw new KeyNotFoundException($"Brand {id} not found");

                throw new InvalidOperationException(
                    $"Cannot delete brand with ID {id} - {existing.MachineCount} machine(s) are associated with it");
            }

            _logger.LogInformation("Deleted brand {BrandId}", id);
        }

        // ===================== HELPERS =====================

        private Task<int> LockBrandTableAsync() =>
            _db.ExecuteAsync($"LOCK TABLE {BrandTable} IN EXCLUSIVE MODE WAIT 10");

        private async Task EnsureNameIsFreeAsync(string name, int excludeId = 0)
        {
            var count = await _db.ExecuteScalarAsync<int>(
                $"SELECT COUNT(*) FROM {BrandTable} WHERE LOWER(brand_name) = LOWER(:Name) AND brand_id <> :ExcludeId",
                new { Name = name, ExcludeId = excludeId });

            if (count > 0)
                throw new InvalidOperationException($"Brand '{name}' already exists");
        }

        private static string EscapeLike(string value) =>
            value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
    }
}