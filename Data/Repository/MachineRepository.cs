using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class MachineRepository : IMachineRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<MachineRepository> _logger;

        public MachineRepository(
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<MachineRepository> logger)
        {
            _db = db;
            _client = client;
            _logger = logger;
        }

        // ===================== READ =====================

        public async Task<Machine> GetByTagNoAsync(string tagNo)
        {
            var row = await _db.QueryFirstOrDefaultAsync<MachineRow>(
                $"{MachineSql.Select} WHERE m.machine_tagno = :TagNo FETCH FIRST 1 ROWS ONLY",
                new { TagNo = tagNo });
            return row?.ToEntity()!;
        }

        public async Task<Machine> GetByTagNoNormalizedAsync(string tagNo)
        {
            if (string.IsNullOrWhiteSpace(tagNo)) return null!;

            var row = await _db.QueryFirstOrDefaultAsync<MachineRow>(
                $"{MachineSql.Select} WHERE UPPER(REPLACE(m.machine_tagno, ' ', '')) = :Tag FETCH FIRST 1 ROWS ONLY",
                new { Tag = MachineSql.NormalizeTag(tagNo) });
            return row?.ToEntity()!;
        }

        public async Task<Machine> GetByIdAsync(int id)
        {
            var row = await _db.QueryFirstOrDefaultAsync<MachineRow>(
                $"{MachineSql.Select} WHERE m.machine_id = :Id", new { Id = id });
            return row?.ToEntity()!;
        }

        public async Task<IEnumerable<Machine>> GetAllAsync()
        {
            var rows = await _db.QueryAsync<MachineRow>($"{MachineSql.Select} ORDER BY m.machine_name");
            return rows.Select(r => r.ToEntity()).ToList();
        }

        public async Task<IEnumerable<Machine>> GetByLineIdAsync(int lineId)
        {
            var rows = await _db.QueryAsync<MachineRow>(
                $"{MachineSql.Select} WHERE m.current_id = :LineId ORDER BY m.machine_name",
                new { LineId = lineId });
            return rows.Select(r => r.ToEntity()).ToList();
        }

        public async Task<IEnumerable<AvailableMachineDto>> GetAvailableMachinesAsync()
        {
            var rows = await _db.QueryAsync<MachineRow>($"{MachineSql.Select} WHERE m.is_active = 1");

            return rows.Select(r => new AvailableMachineDto
            {
                MachineId = r.MachineId,
                MachineTagNo = r.MachineTagno,
                MachineName = r.MachineName,
                MachineModel = r.MachineModel,
                TypeName = r.TypeName,
                BrandName = r.BrandName,
                IsAvailable = true
            }).ToList();
        }

        public async Task<bool> ExistsByTagNoNormalizedAsync(string tagNo)
        {
            if (string.IsNullOrWhiteSpace(tagNo)) return false;

            return await _db.ExecuteScalarAsync<int>(
                $"SELECT COUNT(*) FROM {MachineSql.Table} WHERE UPPER(REPLACE(machine_tagno, ' ', '')) = :Tag",
                new { Tag = MachineSql.NormalizeTag(tagNo) }) > 0;
        }

        public async Task<bool> ExistsAsync(int id) =>
            await _db.ExecuteScalarAsync<int>(
                $"SELECT COUNT(*) FROM {MachineSql.Table} WHERE machine_id = :Id", new { Id = id }) > 0;

        public Task<int> GetTotalCountAsync() =>
            _db.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {MachineSql.Table}");

        public async Task<PagedMachineResult> GetPagedAsync(
            int page,
            int pageSize,
            string searchTerm = null,
            int? typeId = null,
            int? brandId = null)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 10000);

            var conditions = new List<string>();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                conditions.Add(@"(LOWER(m.machine_tagno) LIKE :Term ESCAPE '\'
                              OR LOWER(m.machine_name) LIKE :Term ESCAPE '\'
                              OR LOWER(m.machine_model) LIKE :Term ESCAPE '\'
                              OR LOWER(b.brand_name) LIKE :Term ESCAPE '\'
                              OR LOWER(t.type_name) LIKE :Term ESCAPE '\')");
            }
            if (typeId.HasValue) conditions.Add("m.type_id = :TypeId");
            if (brandId.HasValue) conditions.Add("m.brand_id = :BrandId");

            var where = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : string.Empty;

            var param = new
            {
                Term = MachineSql.LikeTerm(searchTerm ?? string.Empty),
                TypeId = typeId,
                BrandId = brandId,
                RowOffset = (page - 1) * pageSize,
                PageSize = pageSize
            };

            var total = await _db.ExecuteScalarAsync<int>($"SELECT COUNT(*) {MachineSql.From}{where}", param);

            var rows = await _db.QueryAsync<MachineRow>(
                $"{MachineSql.Select}{where} ORDER BY m.machine_name, m.machine_id " +
                "OFFSET :RowOffset ROWS FETCH NEXT :PageSize ROWS ONLY",
                param);

            return new PagedMachineResult
            {
                Items = rows.Select(r => r.ToEntity()).ToList(),
                TotalCount = total
            };
        }

        // ===================== WRITE =====================

        public async Task AssignToLineAsync(int machineId, int? lineId)
        {
            var affected = await _db.ExecuteAsync(
                $@"UPDATE {MachineSql.Table}
                      SET current_id = :LineId, mby = :Mby, mip = :Mip, mdate = SYSDATE
                    WHERE machine_id = :MachineId",
                new
                {
                    LineId = lineId ?? 0,
                    Mby = _client.GetEmployeeId(),
                    Mip = _client.GetIpAddress(),
                    MachineId = machineId
                });

            if (affected == 0)
                throw new KeyNotFoundException($"Machine with ID {machineId} not found");

            _logger.LogInformation("Machine {MachineId} line set to {LineId}", machineId, lineId ?? 0);
        }
    }

    public class PagedMachineResult
    {
        public IEnumerable<Machine> Items { get; set; }
        public int TotalCount { get; set; }
    }
}