using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.OpSetup;
using Virtual_Sweing_Unit_Web_Based.Repositories;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    // =====================================================================
    // Scan guard: a machine with an open employee scan can't be released.
    // =====================================================================
    public interface IMachineScanGuard
    {
        /// <summary>Trimmed MACHINE_IDs that currently have an employee scanned in.</summary>
        Task<HashSet<string>> GetMachineIdsWithOpenScansAsync();
    }

    public class EmpScanMachineGuard : IMachineScanGuard
    {
        private readonly SapHanaConnectionFactory _cf;
        public EmpScanMachineGuard(SapHanaConnectionFactory cf) => _cf = cf;

        // Open scan = employee scanned in, not yet scanned out (same rule EmployeeRepository uses).
        private const string OpenScanSql = @"
            SELECT DISTINCT RTRIM(machine_id)
            FROM saphanadb.zpp_vs_emp_scnlg
            WHERE scan_out_time IS NULL OR scan_out_time = 0";

        public async Task<HashSet<string>> GetMachineIdsWithOpenScansAsync()
        {
            var ids = await _cf.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<string>(OpenScanSql)).ToList());
            return ids.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToHashSet();
        }
    }

    // =====================================================================
    // Operation master
    // =====================================================================
    public interface IOpMasterService
    {
        Task<PagedResult<OpMasterDto>> GetPagedAsync(OpMasterFilterDto filter);
        Task<OpMasterDto> GetByIdAsync(int id);
        Task<OpMasterDto> CreateAsync(SaveOpMasterDto dto, string user);
        Task<OpMasterDto> UpdateAsync(SaveOpMasterDto dto);
        Task DeleteAsync(int id);
        Task<List<MachineTypeLookupDto>> GetMachineTypesAsync();
        Task<List<OpLineLookupDto>> GetLinesAsync();
    }

    public class OpMasterService : IOpMasterService
    {
        private readonly IOpSetupRepository _repo;
        public OpMasterService(IOpSetupRepository repo) => _repo = repo;

        public async Task<PagedResult<OpMasterDto>> GetPagedAsync(OpMasterFilterDto filter)
        {
            var (rows, total) = await _repo.GetOpMastersPagedAsync(filter);
            var page = Math.Max(filter.Page, 1);
            var size = Math.Clamp(filter.PageSize, 1, 500);
            return new PagedResult<OpMasterDto>(rows.Select(ToDto).ToList(), total, page, size);
        }

        public async Task<OpMasterDto> GetByIdAsync(int id)
        {
            var row = await _repo.GetOpMasterAsync(id) ?? throw new KeyNotFoundException($"Operation {id} not found");
            return ToDto(row);
        }

        public async Task<OpMasterDto> CreateAsync(SaveOpMasterDto dto, string user)
        {
            Validate(dto);
            if (await _repo.OpMasterNameExistsAsync(dto.OpName, null))
                throw new InvalidOperationException($"Operation '{dto.OpName}' already exists.");
            var id = await _repo.CreateOpMasterAsync(dto, user);
            return await GetByIdAsync(id);
        }

        public async Task<OpMasterDto> UpdateAsync(SaveOpMasterDto dto)
        {
            Validate(dto);
            if (await _repo.OpMasterNameExistsAsync(dto.OpName, dto.OpMasterId))
                throw new InvalidOperationException($"Operation '{dto.OpName}' already exists.");
            await _repo.UpdateOpMasterAsync(dto);
            return await GetByIdAsync(dto.OpMasterId);
        }

        public Task DeleteAsync(int id) => _repo.DeleteOpMasterAsync(id);
        public Task<List<MachineTypeLookupDto>> GetMachineTypesAsync() => _repo.GetMachineTypesAsync();
        public Task<List<OpLineLookupDto>> GetLinesAsync() => _repo.GetLinesAsync();

        private static void Validate(SaveOpMasterDto dto)
        {
            dto.OpName = (dto.OpName ?? "").Trim();
            if (dto.OpName.Length == 0) throw new ArgumentException("Operation name is required.");
            if (dto.OpName.Length > 100) throw new ArgumentException("Operation name is limited to 100 characters.");
            if (dto.OpSam < 0 || dto.OpRate < 0 || dto.OperatorReq < 0) throw new ArgumentException("SAM, rate and operators cannot be negative.");

            // normalise "3, 7,3" -> "3,7"
            var types = (dto.MachineType ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            dto.MachineType = string.Join(",", types);
            if (dto.MachineType.Length > 100) throw new ArgumentException("Too many machine types selected (max 100 characters).");
        }

        private static OpMasterDto ToDto(OpMasterRow r) => new()
        {
            OpMasterId = SapIdConverter.FromSap(r.OpMasterId.Trim()),
            OpName = (r.OpName ?? "").Trim(),
            OpSam = r.OpSam,
            OpRate = r.OpRate,
            OperatorReq = r.OperatorReq,
            MachineType = string.IsNullOrWhiteSpace(r.MachineType) ? null : r.MachineType.Trim(),
            ModelUsageCount = r.ModelUsageCount
        };
    }

    // =====================================================================
    // Model operations + line setup
    // =====================================================================
    public interface ILineSetupService
    {
        // model -> operations
        Task<List<ModelOpDto>> GetModelOpsAsync(int modelMasterId);
        Task AddModelOpsAsync(AddModelOpsDto dto, string user);
        Task UpdateModelOpAsync(int mdlOpId, UpdateModelOpDto dto);
        Task SetModelOpActiveAsync(int mdlOpId, bool active);
        Task RemoveModelOpAsync(int mdlOpId);
        Task ReorderModelOpsAsync(int modelMasterId, List<int> orderedMdlOpIds);

        // line -> model -> operation -> machines
        Task<List<LineSetupAssignmentDto>> GetAssignmentsAsync(int? lineId);
        Task<List<AvailableMachineDto>> GetAvailableMachinesAsync(int asgId, int mdlOpId);
        Task<int> MapMachineAsync(MapMachineDto dto);
        Task ReleaseMachineAsync(int mlomId);
        /// <summary>Call when a model is ended / changed on a line. Throws if someone is still scanned in.</summary>
        Task ReleaseAllForAssignmentAsync(int asgId);
        /// <summary>For the scan flow: value to store in empscanlog.operation_id for this machine (OP_M_ID).</summary>
        Task<int?> GetOpMasterIdForMachineAsync(int machineId);
    }

    public class LineSetupService : ILineSetupService
    {
        private readonly IOpSetupRepository _repo;
        private readonly IMachineScanGuard _guard;
        private readonly ILogger<LineSetupService> _logger;

        public LineSetupService(IOpSetupRepository repo, IMachineScanGuard guard, ILogger<LineSetupService> logger)
        {
            _repo = repo; _guard = guard; _logger = logger;
        }

        // ---------- model operations ----------
        public async Task<List<ModelOpDto>> GetModelOpsAsync(int modelMasterId)
        {
            var rows = await _repo.GetModelOpsAsync(modelMasterId);
            return rows.Select(r => new ModelOpDto
            {
                MdlOpId = SapIdConverter.FromSap(r.MdlOpId.Trim()),
                ModelMasterId = SapIdConverter.FromSap(r.ModelMasterId.Trim()),
                OpMasterId = SapIdConverter.FromSap(r.OpMasterId.Trim()),
                OpName = (r.OpName ?? "").Trim(),
                SeqOrder = r.SeqOrder,
                OpSam = r.OpSam ?? 0,
                OpRate = r.OpRate ?? 0,
                OperatorReq = r.OperatorReq ?? 0,
                MachineType = string.IsNullOrWhiteSpace(r.MachineType) ? null : r.MachineType.Trim(),
                IsActive = (r.IsActive ?? "").Trim() == "1"
            }).ToList();
        }

        public async Task AddModelOpsAsync(AddModelOpsDto dto, string user)
        {
            if (dto.OpMasterIds == null || dto.OpMasterIds.Count == 0)
                throw new ArgumentException("Select at least one operation.");
            await _repo.AddModelOpsAsync(dto.ModelMasterId, dto.OpMasterIds, user);
        }

        public Task UpdateModelOpAsync(int mdlOpId, UpdateModelOpDto dto)
        {
            if (dto.OpSam < 0 || dto.OpRate < 0 || dto.OperatorReq < 0)
                throw new ArgumentException("Values cannot be negative.");
            return _repo.UpdateModelOpAsync(mdlOpId, dto);
        }

        public Task SetModelOpActiveAsync(int mdlOpId, bool active) => _repo.SetModelOpActiveAsync(mdlOpId, active);
        public Task RemoveModelOpAsync(int mdlOpId) => _repo.RemoveModelOpAsync(mdlOpId);
        public Task ReorderModelOpsAsync(int modelMasterId, List<int> ids) => _repo.ReorderModelOpsAsync(modelMasterId, ids);

        // ---------- line setup ----------
        public async Task<List<LineSetupAssignmentDto>> GetAssignmentsAsync(int? lineId)
        {
            var asgs = await _repo.GetActiveAssignmentsAsync(lineId);
            var ops = await _repo.GetAssignmentOperationsAsync(lineId);
            var macs = await _repo.GetAssignmentMachinesAsync(lineId);
            var scanned = await _guard.GetMachineIdsWithOpenScansAsync();

            var opsByAsg = ops.GroupBy(o => o.AsgId.Trim()).ToDictionary(g => g.Key, g => g.ToList());
            var macsByOp = macs.GroupBy(m => (m.AsgId.Trim(), m.MdlOpId.Trim())).ToDictionary(g => g.Key, g => g.ToList());

            return asgs.Select(a =>
            {
                var key = a.AsgId.Trim();
                var dto = new LineSetupAssignmentDto
                {
                    AsgId = SapIdConverter.FromSap(key),
                    LineId = SapIdConverter.FromSap(a.LineId.Trim()),
                    LineName = (a.LineName ?? "").Trim(),
                    ModelMasterId = SapIdConverter.FromSap(a.ModelMasterId.Trim()),
                    ModelCode = (a.ModelCode ?? "").Trim(),
                    ModelName = (a.ModelName ?? "").Trim()
                };
                if (opsByAsg.TryGetValue(key, out var list))
                {
                    foreach (var o in list)
                    {
                        var opKey = o.MdlOpId.Trim();
                        macsByOp.TryGetValue((key, opKey), out var mm);
                        dto.Operations.Add(new LineSetupOperationDto
                        {
                            MdlOpId = SapIdConverter.FromSap(opKey),
                            OpMasterId = SapIdConverter.FromSap(o.OpMasterId.Trim()),
                            OpName = (o.OpName ?? "").Trim(),
                            SeqOrder = o.SeqOrder,
                            OpSam = o.OpSam ?? 0,
                            OperatorReq = o.OperatorReq ?? 0,
                            MachineType = string.IsNullOrWhiteSpace(o.MachineType) ? null : o.MachineType.Trim(),
                            Machines = (mm ?? new()).Select(m => new MappedMachineDto
                            {
                                MlomId = SapIdConverter.FromSap(m.MlomId.Trim()),
                                MachineId = SapIdConverter.FromSap(m.MachineId.Trim()),
                                MachineTagno = m.MachineTagno?.Trim(),
                                MachineName = m.MachineName?.Trim(),
                                StartDate = ParseTs(m.StartDate),
                                HasActiveScan = scanned.Contains(m.MachineId.Trim())
                            }).ToList()
                        });
                    }
                }
                return dto;
            }).ToList();
        }

        public async Task<List<AvailableMachineDto>> GetAvailableMachinesAsync(int asgId, int mdlOpId)
        {
            var rows = await _repo.GetAvailableMachinesAsync(asgId, mdlOpId);
            return rows.Select(r => new AvailableMachineDto
            {
                MachineId = SapIdConverter.FromSap(r.MachineId.Trim()),
                MachineTagno = r.MachineTagno?.Trim(),
                MachineName = r.MachineName?.Trim(),
                MachineModel = r.MachineModel?.Trim()
            }).ToList();
        }

        public Task<int> MapMachineAsync(MapMachineDto dto) => _repo.MapMachineAsync(dto.AsgId, dto.MdlOpId, dto.MachineId);

        public async Task ReleaseMachineAsync(int mlomId)
        {
            var machineId = await _repo.GetOpenMappingMachineIdAsync(mlomId)
                ?? throw new KeyNotFoundException("Machine mapping not found or already released.");
            var scanned = await _guard.GetMachineIdsWithOpenScansAsync();
            if (scanned.Contains(machineId.Trim()))
                throw new InvalidOperationException("An employee is scanned in on this machine. Scan out first, then release it.");
            await _repo.ReleaseMachineAsync(mlomId);
        }

        public async Task ReleaseAllForAssignmentAsync(int asgId)
        {
            var machineIds = await _repo.GetOpenMachineIdsForAssignmentAsync(asgId);
            if (machineIds.Count == 0) return;
            var scanned = await _guard.GetMachineIdsWithOpenScansAsync();
            var blocked = machineIds.Where(m => scanned.Contains(m.Trim())).ToList();
            if (blocked.Count > 0)
                throw new InvalidOperationException(
                    $"{blocked.Count} machine(s) still have an employee scanned in. Scan them out before ending/changing the model on this line.");
            await _repo.ReleaseAllForAssignmentAsync(asgId);
            _logger.LogInformation("Released {Count} machines for assignment {AsgId}", machineIds.Count, asgId);
        }

        public async Task<int?> GetOpMasterIdForMachineAsync(int machineId)
        {
            var id = await _repo.GetOpMasterIdForMachineAsync(machineId);
            return string.IsNullOrWhiteSpace(id) ? null : SapIdConverter.FromSap(id.Trim());
        }

        private static DateTime? ParseTs(decimal? v)
        {
            if (!v.HasValue || v.Value <= 0) return null;
            var s = decimal.Truncate(v.Value).ToString("0").PadLeft(14, '0');
            return DateTime.TryParseExact(s, "yyyyMMddHHmmss",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt) ? dt : null;
        }
    }
}