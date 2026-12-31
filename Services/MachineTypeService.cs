using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using MachineTypeDto = Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine.MachineTypeDto;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class MachineTypeService : IMachineTypeService
    {
        private const string TypeTable = "ZPP_VS_MACHTYP";
        private const string MachineTable = "ZPP_VS_MACHINES";
        private const int FirstTypeId = 100000;

        private const string SelectType = $@"
            SELECT t.type_id AS TypeId,
                   t.type_name AS TypeName,
                   t.abrv AS Abrv,
                   (SELECT COUNT(*) FROM {MachineTable} m WHERE m.type_id = t.type_id) AS MachineCount
              FROM {TypeTable} t";

        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<MachineTypeService> _logger;

        public MachineTypeService(
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<MachineTypeService> logger)
        {
            _db = db;
            _client = client;
            _logger = logger;
        }

        // Dapper converts Oracle NUMBER to int through settable properties
        private sealed class TypeRow
        {
            public int TypeId { get; set; }
            public string? TypeName { get; set; }
            public string? Abrv { get; set; }
            public int MachineCount { get; set; }

            public MachineTypeDto ToDto() => new(TypeId, TypeName, Abrv, MachineCount);
        }

        // ===================== READ =====================

        public async Task<PagedResult<MachineTypeDto>> GetPagedAsync(MachineTypeFilterDto filter)
        {
            var page = Math.Max(filter.Page, 1);
            var pageSize = Math.Clamp(filter.PageSize, 1, 1000);
            var search = filter.SearchTerm?.Trim();

            var where = string.IsNullOrEmpty(search)
                ? string.Empty
                : @" WHERE LOWER(t.type_name) LIKE :Term ESCAPE '\'
                        OR LOWER(t.abrv) LIKE :Term ESCAPE '\'
                        OR t.type_id = :SearchId";

            // Whitelisted ORDER BY (never concatenate user input)
            var orderBy = filter.SortColumn?.ToLowerInvariant() switch
            {
                "name" => filter.SortDesc ? "t.type_name DESC, t.type_id" : "t.type_name ASC, t.type_id",
                "abrv" => filter.SortDesc ? "t.abrv DESC, t.type_id" : "t.abrv ASC, t.type_id",
                _ => filter.SortDesc ? "t.type_id DESC" : "t.type_id ASC"
            };

            var param = new
            {
                Term = $"%{EscapeLike(search?.ToLowerInvariant() ?? string.Empty)}%",
                SearchId = int.TryParse(search, out var id) ? id : (int?)null,
                RowOffset = (page - 1) * pageSize,
                PageSize = pageSize
            };

            var total = await _db.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {TypeTable} t{where}", param);

            // Oracle 12c+ paging
            var rows = await _db.QueryAsync<TypeRow>(
                $"{SelectType}{where} ORDER BY {orderBy} OFFSET :RowOffset ROWS FETCH NEXT :PageSize ROWS ONLY",
                param);

            var items = rows.Select(r => r.ToDto()).ToList();
            return new PagedResult<MachineTypeDto>(items, total, page, pageSize);
        }

        public async Task<MachineTypeDto?> GetByIdAsync(int id)
        {
            var row = await _db.QueryFirstOrDefaultAsync<TypeRow>($"{SelectType} WHERE t.type_id = :Id", new { Id = id });
            return row?.ToDto();
        }

        public async Task<IEnumerable<MachineTypeLookupDto>> GetLookupAsync() =>
            await _db.QueryAsync<MachineTypeLookupDto>(
                $"SELECT type_id AS TypeId, type_name AS TypeName, abrv AS Abrv FROM {TypeTable} ORDER BY type_name");

        // ===================== WRITE =====================

        public async Task<MachineTypeDto> CreateAsync(CreateMachineTypeDto dto)
        {
            var name = dto.TypeName.Trim();
            var abrv = dto.Abrv.Trim().ToUpperInvariant();
            var empId = _client.GetEmployeeId();
            var ip = _client.GetIpAddress();

            var newId = await _db.InTransactionAsync(async () =>
            {
                // Stops two users getting the same MAX+1; released on commit/rollback
                await _db.ExecuteAsync($"LOCK TABLE {TypeTable} IN EXCLUSIVE MODE WAIT 10");

                var id = await _db.ExecuteScalarAsync<int>(
                    $"SELECT NVL(MAX(type_id), :Seed) + 1 FROM {TypeTable}",
                    new { Seed = FirstTypeId - 1 });

                await _db.ExecuteAsync(
                    $@"INSERT INTO {TypeTable} (type_id, type_name, abrv, eby, eip, edate)
                       VALUES (:Id, :Name, :Abrv, :Eby, :Eip, SYSDATE)",
                    new { Id = id, Name = name, Abrv = abrv, Eby = empId, Eip = ip });

                return id;
            });

            _logger.LogInformation("Machine type {TypeId} created by {EmpId} from {Ip}", newId, empId, ip);
            return new MachineTypeDto(newId, name, abrv, 0);
        }

        public async Task<MachineTypeDto> UpdateAsync(UpdateMachineTypeDto dto)
        {
            var affected = await _db.ExecuteAsync(
                $"UPDATE {TypeTable} SET type_name = :Name, abrv = :Abrv WHERE type_id = :Id",
                new { Name = dto.TypeName.Trim(), Abrv = dto.Abrv.Trim().ToUpperInvariant(), Id = dto.TypeId });

            if (affected == 0)
                throw new KeyNotFoundException($"Machine Type with ID {dto.TypeId} not found");

            _logger.LogInformation("Machine type {TypeId} updated by {EmpId} from {Ip}",
                dto.TypeId, _client.GetEmployeeId(), _client.GetIpAddress());

            return (await GetByIdAsync(dto.TypeId))!;
        }

        public async Task DeleteAsync(int id)
        {
            // Check and delete in one statement
            var affected = await _db.ExecuteAsync(
                $@"DELETE FROM {TypeTable}
                    WHERE type_id = :Id
                      AND NOT EXISTS (SELECT 1 FROM {MachineTable} m WHERE m.type_id = :Id)",
                new { Id = id });

            if (affected == 0)
            {
                var existing = await GetByIdAsync(id)
                    ?? throw new KeyNotFoundException($"Machine Type with ID {id} not found");

                throw new InvalidOperationException(
                    $"Cannot delete type with ID {id} - {existing.MachineCount} machine(s) are associated with it");
            }

            _logger.LogInformation("Machine type {TypeId} deleted by {EmpId} from {Ip}",
                id, _client.GetEmployeeId(), _client.GetIpAddress());
        }

        private static string EscapeLike(string value) =>
            value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
    }
}