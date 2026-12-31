using System.Text.RegularExpressions;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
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
        private const int FirstMachineId = 100000;

        private readonly IMachineRepository _repository;
        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<MachineService> _logger;

        public MachineService(
            IMachineRepository repository,
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<MachineService> logger)
        {
            _repository = repository;
            _db = db;
            _client = client;
            _logger = logger;
        }

        private sealed class LookupRow
        {
            public int MachineId { get; set; }
            public string DisplayName { get; set; } = string.Empty;
        }

        // ===================== READ =====================

        public async Task<PagedResult<MachineDto>> GetPagedAsync(MachineFilterDto filter)
        {
            var pageSize = Math.Clamp(filter.PageSize, 1, 10000);
            var page = Math.Max(filter.Page, 1);

            var conditions = new List<string>();
            if (filter.TypeId.HasValue) conditions.Add("m.type_id = :TypeId");
            if (filter.BrandId.HasValue) conditions.Add("m.brand_id = :BrandId");
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                conditions.Add(@"(LOWER(m.machine_name) LIKE :Term ESCAPE '\'
                              OR LOWER(m.machine_model) LIKE :Term ESCAPE '\'
                              OR LOWER(m.machine_tagno) LIKE :Term ESCAPE '\')");
            }

            var where = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : string.Empty;
            var term = MachineSql.LikeTerm(filter.SearchTerm ?? string.Empty);

            var total = await _db.ExecuteScalarAsync<int>(
                $"SELECT COUNT(*) {MachineSql.From}{where}",
                new { filter.TypeId, filter.BrandId, Term = term });

            // Clamp to the last page if a filter shrank the results
            var totalPages = (int)Math.Ceiling(total / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var rows = await _db.QueryAsync<MachineRow>(
                $"{MachineSql.Select}{where} ORDER BY m.machine_id DESC " +
                "OFFSET :RowOffset ROWS FETCH NEXT :PageSize ROWS ONLY",
                new
                {
                    filter.TypeId,
                    filter.BrandId,
                    Term = term,
                    RowOffset = (page - 1) * pageSize,
                    PageSize = pageSize
                });

            return new PagedResult<MachineDto>(rows.Select(r => r.ToDto()).ToList(), total, page, pageSize);
        }

        public async Task<IEnumerable<MachineDto>> SearchAllAsync(string searchTerm, int? typeId = null, int? brandId = null)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return Enumerable.Empty<MachineDto>();

            var sql = MachineSql.Select + @"
                WHERE (LOWER(m.machine_name) LIKE :Term ESCAPE '\'
                    OR LOWER(m.machine_model) LIKE :Term ESCAPE '\'
                    OR LOWER(m.machine_tagno) LIKE :Term ESCAPE '\'
                    OR LOWER(b.brand_name) LIKE :Term ESCAPE '\'
                    OR LOWER(t.type_name) LIKE :Term ESCAPE '\'
                    OR LOWER(l.line_name) LIKE :Term ESCAPE '\')";

            if (typeId.HasValue) sql += " AND m.type_id = :TypeId";
            if (brandId.HasValue) sql += " AND m.brand_id = :BrandId";

            var rows = await _db.QueryAsync<MachineRow>(
                sql + " ORDER BY m.machine_tagno",
                new { Term = MachineSql.LikeTerm(searchTerm), TypeId = typeId, BrandId = brandId });

            return rows.Select(r => r.ToDto()).ToList();
        }

        public async Task<MachineDto?> GetByIdAsync(int id)
        {
            var row = await _db.QueryFirstOrDefaultAsync<MachineRow>(
                $"{MachineSql.Select} WHERE m.machine_id = :Id", new { Id = id });
            return row?.ToDto();
        }

        public async Task<MachineDto?> GetByTagNoAsync(string tagNo)
        {
            var row = await _db.QueryFirstOrDefaultAsync<MachineRow>(
                $"{MachineSql.Select} WHERE m.machine_tagno = :TagNo FETCH FIRST 1 ROWS ONLY",
                new { TagNo = tagNo });
            return row?.ToDto();
        }

        public async Task<IEnumerable<MachineLookupDto>> GetLookupAsync()
        {
            var rows = await _db.QueryAsync<LookupRow>($@"
                SELECT machine_id AS MachineId,
                       COALESCE(machine_tagno, 'NO-TAG') || ' - ' ||
                       COALESCE(machine_name, 'NO-NAME') ||
                       CASE WHEN machine_model IS NOT NULL THEN ' (' || machine_model || ')' END AS DisplayName
                  FROM {MachineSql.Table}
                 ORDER BY machine_tagno");

            return rows.Select(r => new MachineLookupDto(r.MachineId, r.DisplayName)).ToList();
        }

        public async Task<MachineValidationResult> ValidateTagNoAsync(string tagNo, int? excludeMachineId = null)
        {
            if (string.IsNullOrWhiteSpace(tagNo))
                return new() { IsValid = false, ErrorMessage = "Machine Tag No is required" };

            if (!Regex.IsMatch(tagNo, @"^[a-zA-Z0-9\s\-_]+$"))
                return new() { IsValid = false, ErrorMessage = "Machine Tag No contains invalid characters" };

            var existing = await _repository.GetByTagNoNormalizedAsync(tagNo);
            if (existing is null || existing.MachineId == excludeMachineId)
                return new() { IsValid = true };

            return new()
            {
                IsValid = false,
                Exists = true,
                ErrorMessage = $"Machine Tag No '{tagNo}' already exists",
                ExistingMachine = MapToDto(existing)
            };
        }

        // ===================== WRITE =====================

        public async Task<MachineDto> CreateAsync(CreateMachineDto dto)
        {
            var empId = _client.GetEmployeeId();
            var ip = _client.GetIpAddress();

            var newId = await _db.InTransactionAsync(async () =>
            {
                await LockTableAsync();
                await EnsureTagIsFreeAsync(dto.MachineTagno);

                var id = await _db.ExecuteScalarAsync<int>(
                    $"SELECT NVL(MAX(machine_id), :Seed) + 1 FROM {MachineSql.Table}",
                    new { Seed = FirstMachineId - 1 });

                await _db.ExecuteAsync(
                    $@"INSERT INTO {MachineSql.Table}
                         (machine_id, machine_name, machine_model, machine_tagno, machine_category,
                          type_id, brand_id, current_id, eby, eip, edate)
                       VALUES
                         (:Id, :MachineName, :MachineModel, :MachineTagno, :Category,
                          :TypeId, :BrandId, 0, :Eby, :Eip, SYSDATE)",
                    new
                    {
                        Id = id,
                        dto.MachineName,
                        dto.MachineModel,
                        dto.MachineTagno,
                        Category = dto.MachineCategory ?? "MANUAL",
                        dto.TypeId,
                        dto.BrandId,
                        Eby = empId,
                        Eip = ip
                    });

                return id;
            });

            _logger.LogInformation("Machine {MachineId} created by {EmpId} from {Ip}", newId, empId, ip);
            return await GetByIdAsync(newId)
                ?? throw new InvalidOperationException("Failed to retrieve created machine");
        }

        public async Task<MachineDto> UpdateAsync(UpdateMachineDto dto)
        {
            var empId = _client.GetEmployeeId();
            var ip = _client.GetIpAddress();

            await _db.InTransactionAsync(async () =>
            {
                await LockTableAsync();
                await EnsureTagIsFreeAsync(dto.MachineTagno, dto.MachineId);

                // eby, eip and edate are never touched on update
                var affected = await _db.ExecuteAsync(
                    $@"UPDATE {MachineSql.Table}
                          SET machine_name = :MachineName,
                              machine_model = :MachineModel,
                              machine_tagno = :MachineTagno,
                              machine_category = :Category,
                              type_id = :TypeId,
                              brand_id = :BrandId,
                              mby = :Mby,
                              mip = :Mip,
                              mdate = SYSDATE
                        WHERE machine_id = :MachineId",
                    new
                    {
                        dto.MachineName,
                        dto.MachineModel,
                        dto.MachineTagno,
                        Category = dto.MachineCategory ?? "MANUAL",
                        dto.TypeId,
                        dto.BrandId,
                        Mby = empId,
                        Mip = ip,
                        dto.MachineId
                    });

                if (affected == 0)
                    throw new KeyNotFoundException($"Machine {dto.MachineId} not found");

                return affected;
            });

            _logger.LogInformation("Machine {MachineId} updated by {EmpId} from {Ip}", dto.MachineId, empId, ip);
            return await GetByIdAsync(dto.MachineId)
                ?? throw new InvalidOperationException("Failed to retrieve updated machine");
        }

        public async Task DeleteAsync(int id)
        {
            var affected = await _db.ExecuteAsync(
                $"DELETE FROM {MachineSql.Table} WHERE machine_id = :Id", new { Id = id });

            if (affected == 0) throw new KeyNotFoundException($"Machine {id} not found");

            _logger.LogInformation("Machine {MachineId} deleted by {EmpId} from {Ip}",
                id, _client.GetEmployeeId(), _client.GetIpAddress());
        }

        // ===================== HELPERS =====================

        private Task<int> LockTableAsync() =>
            _db.ExecuteAsync($"LOCK TABLE {MachineSql.Table} IN EXCLUSIVE MODE WAIT 10");

        private async Task EnsureTagIsFreeAsync(string? tagNo, int excludeId = 0)
        {
            if (string.IsNullOrWhiteSpace(tagNo)) return;

            var count = await _db.ExecuteScalarAsync<int>(
                $@"SELECT COUNT(*) FROM {MachineSql.Table}
                    WHERE UPPER(REPLACE(machine_tagno, ' ', '')) = :Tag AND machine_id <> :ExcludeId",
                new { Tag = MachineSql.NormalizeTag(tagNo), ExcludeId = excludeId });

            if (count > 0)
                throw new InvalidOperationException($"Machine Tag No '{tagNo}' already exists");
        }

        private static MachineDto MapToDto(Machine machine) => new()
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