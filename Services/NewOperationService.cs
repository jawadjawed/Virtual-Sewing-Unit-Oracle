//using System.Globalization;
//using Virtual_Sweing_Unit_Web_Based.Data.Repository;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation;

//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public interface InewOperationService
//    {
//        Task<IEnumerable<Models.DTO.NewOperation.NewOperationDto>> GetAllAsync();
//        Task<Models.DTO.NewOperation.NewOperationDto?> GetByIdAsync(string id);
//        Task<Models.DTO.NewOperation.NewOperationDto> CreateAsync(NewCreateOperationDto dto);
//        Task<Models.DTO.NewOperation.NewOperationDto> UpdateAsync(string id, NewUpdateOperationDto dto);
//        Task DeleteAsync(string id);
//        Task<IEnumerable<newMachineTypeLookupDto>> GetMachineTypesAsync();
//    }
//    public class NewOperationService : InewOperationService
//    {
//        private readonly INewOperationRepository _repo;
//        private readonly ILogger<NewOperationService> _logger;

//        public NewOperationService(INewOperationRepository repo, ILogger<NewOperationService> logger)
//        {
//            _repo = repo;
//            _logger = logger;
//        }

//        public async Task<IEnumerable<Models.DTO.NewOperation.NewOperationDto>> GetAllAsync()
//        {
//            var operations = (await _repo.GetAllAsync()).ToList();

//            var result = new List<Models.DTO.NewOperation.NewOperationDto>(operations.Count);
//            foreach (var op in operations)
//            {
//                var dto = Map(op);
//                dto.ModelUsageCount = await _repo.GetModelUsageCountAsync(op.OpMId);
//                result.Add(dto);
//            }
//            return result;
//        }

//        public async Task<Models.DTO.NewOperation.NewOperationDto?> GetByIdAsync(string id)
//        {
//            var op = await _repo.GetByIdAsync(id);
//            if (op == null) return null;
//            var dto = Map(op);
//            dto.ModelUsageCount = await _repo.GetModelUsageCountAsync(op.OpMId);
//            return dto;
//        }

//        public Task<IEnumerable<newMachineTypeLookupDto>> GetMachineTypesAsync() => _repo.GetMachineTypesAsync();

//        public async Task<Models.DTO.NewOperation.NewOperationDto> CreateAsync(NewCreateOperationDto dto)
//        {
//            var name = dto.OpName.Trim();

//            var existing = await _repo.GetByNameAsync(name);
//            if (existing != null)
//                throw new InvalidOperationException($"Operation '{name}' already exists");

//            // MACHINE_TYPE is NOT NULL in ZPP_VS_OP_MASTER, so a type is mandatory.
//            var machineType = await ResolveMachineTypeAsync(dto.MachineType);

//            var entity = new NewOperationMaster
//            {
//                OpName = name,
//                OpSam = dto.OpSam,
//                OpRate = dto.OpRate,
//                MachineType = machineType,
//                OpOperatorReq = dto.OpOperatorReq
//            };

//            var created = await _repo.CreateAsync(entity);
//            _logger.LogInformation("Operation {OpName} created with ID {OpMId}", created.OpName, created.OpMId);
//            return Map(created);
//        }

//        public async Task<Models.DTO.NewOperation.NewOperationDto> UpdateAsync(string id, NewUpdateOperationDto dto)
//        {
//            var op = await _repo.GetByIdAsync(id)
//                ?? throw new KeyNotFoundException($"Operation {id} not found");

//            var newName = dto.OpName.Trim();

//            // Duplicate check only when the name changed; ignore this row itself
//            if (!string.Equals(op.OpName?.Trim(), newName, StringComparison.OrdinalIgnoreCase))
//            {
//                var existing = await _repo.GetByNameAsync(newName);
//                if (existing != null &&
//                    !string.Equals(existing.OpMId?.Trim(), id.Trim(), StringComparison.OrdinalIgnoreCase))
//                    throw new InvalidOperationException($"Operation '{newName}' already exists");
//            }

//            // Resolve the chosen type. A legacy value that can't be resolved is kept
//            // only when the user did not change it, so old rows stay editable.
//            var unchanged = !string.IsNullOrWhiteSpace(dto.MachineType) &&
//                string.Equals(op.MachineType?.Trim(), dto.MachineType.Trim(), StringComparison.OrdinalIgnoreCase);

//            string machineType;
//            try
//            {
//                machineType = await ResolveMachineTypeAsync(dto.MachineType);
//            }
//            catch (InvalidOperationException) when (unchanged)
//            {
//                machineType = op.MachineType!.Trim();
//            }

//            op.OpName = newName;
//            op.OpSam = dto.OpSam;
//            op.OpRate = dto.OpRate;
//            op.MachineType = machineType;
//            op.OpOperatorReq = dto.OpOperatorReq;

//            await _repo.UpdateAsync(op);

//            // Reload so the response carries the resolved type name
//            var refreshed = await _repo.GetByIdAsync(id) ?? op;
//            return Map(refreshed);
//        }

//        public async Task DeleteAsync(string id) => await _repo.DeleteAsync(id);

//        // ---------- machine type helpers ----------

//        /// <summary>"3", "3.0" and "3.000" all become "3"; non-numeric text is just trimmed.</summary>
//        private static string NormalizeKey(string? value)
//        {
//            var v = (value ?? string.Empty).Trim();
//            if (decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)
//                && d == decimal.Truncate(d))
//                return decimal.Truncate(d).ToString(CultureInfo.InvariantCulture);
//            return v;
//        }

//        /// <summary>
//        /// Accepts either a type id or a type name and returns the type id as stored in
//        /// zpp_vs_machtyp. Throws when nothing was chosen or the type does not exist.
//        /// </summary>
//        private async Task<string> ResolveMachineTypeAsync(string? input)
//        {
//            if (string.IsNullOrWhiteSpace(input))
//                throw new InvalidOperationException("Machine type is required");

//            var wanted = NormalizeKey(input);
//            var types = (await _repo.GetMachineTypesAsync()).ToList();

//            var match =
//                types.FirstOrDefault(t => string.Equals(NormalizeKey(t.TypeId), wanted, StringComparison.OrdinalIgnoreCase))
//                ?? types.FirstOrDefault(t => string.Equals(t.TypeName?.Trim(), input.Trim(), StringComparison.OrdinalIgnoreCase));

//            if (match == null)
//                throw new InvalidOperationException($"Machine type '{input.Trim()}' does not exist");

//            return match.TypeId.Trim();
//        }

//        private static Models.DTO.NewOperation.NewOperationDto Map(NewOperationMaster op) => new()
//        {
//            OpMId = op.OpMId,
//            OpName = op.OpName,
//            OpSam = op.OpSam,
//            OpRate = op.OpRate,
//            MachineType = op.MachineType,
//            MachineTypeName = op.MachineTypeName,
//            OpOperatorReq = op.OpOperatorReq,
//            CreatedDate = op.CreatedDate
//        };
//    }
//}

using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
using static Virtual_Sweing_Unit_Web_Based.Services.OperationRows;
using NewOperationDto = Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation.NewOperationDto;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface INewOperationService
    {
        Task<IEnumerable<NewOperationDto>> GetAllAsync();
        Task<NewOperationDto?> GetByIdAsync(string id);
        Task<NewOperationDto> CreateAsync(NewCreateOperationDto dto);
        Task<NewOperationDto> UpdateAsync(string id, NewUpdateOperationDto dto);
        Task DeleteAsync(string id);
        Task<IEnumerable<NewMachineTypeLookupDto>> GetMachineTypesAsync();
    }

    /// <summary>
    /// An operation with N machine types is stored as N rows in ZPP_VS_OP_MASTER
    /// (same name / SAM / rate / operators, different MACHINE_TYPE).
    /// Rows are grouped by operation name; the oldest row is the "primary" row that
    /// model operations point at. The API always returns ONE item per operation.
    /// </summary>
    public class NewOperationService : INewOperationService
    {
        private readonly INewOperationRepository _repo;
        private readonly ILogger<NewOperationService> _logger;

        public NewOperationService(INewOperationRepository repo, ILogger<NewOperationService> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        // =====================================================================
        // READS
        // =====================================================================

        public async Task<IEnumerable<NewOperationDto>> GetAllAsync()
        {
            var rows = (await _repo.GetAllAsync()).ToList();
            var names = await TypeNamesAsync();

            var result = new List<NewOperationDto>();
            foreach (var g in rows.GroupBy(r => NameKey(r.OpName)))
            {
                var group = Ordered(g);
                var dto = Map(group[0], TypesOf(group, names));
                dto.ModelUsageCount = await UsageAsync(group);
                result.Add(dto);
            }
            return result;
        }

        public async Task<NewOperationDto?> GetByIdAsync(string id)
        {
            var op = await _repo.GetByIdAsync(id);
            if (op == null) return null;
            return await BuildDtoAsync(op.OpName);
        }

        public async Task<IEnumerable<NewMachineTypeLookupDto>> GetMachineTypesAsync() =>
            (await _repo.GetMachineTypesAsync())
                .Select(t => new NewMachineTypeLookupDto
                {
                    TypeId = (t.TypeId ?? string.Empty).Trim(),
                    TypeName = (t.TypeName ?? string.Empty).Trim()
                })
                .ToList();

        // =====================================================================
        // CREATE: one row per selected machine type
        // =====================================================================

        public async Task<NewOperationDto> CreateAsync(NewCreateOperationDto dto)
        {
            var name = dto.OpName.Trim();

            if ((await GroupOfAsync(name)).Count > 0)
                throw new InvalidOperationException($"Operation '{name}' already exists");

            var typeIds = await ResolveMachineTypesAsync(Requested(dto.MachineTypes, dto.MachineType));

            var createdIds = new List<string>();
            try
            {
                foreach (var typeId in typeIds)
                {
                    var created = await _repo.CreateAsync(new NewOperationMaster
                    {
                        OpName = name,
                        OpSam = dto.OpSam,
                        OpRate = dto.OpRate,
                        MachineType = typeId,
                        OpOperatorReq = dto.OpOperatorReq
                    });
                    createdIds.Add(created.OpMId);
                }
            }
            catch
            {
                // No cross-row transaction available: undo the rows that were already written.
                foreach (var cid in createdIds)
                {
                    try { await _repo.DeleteAsync(cid); }
                    catch (Exception ex) { _logger.LogError(ex, "Rollback failed for operation row {OpMId}", cid); }
                }
                throw;
            }

            _logger.LogInformation("Operation {OpName} created with {Count} machine type(s), rows: {Ids}",
                name, typeIds.Count, string.Join(",", createdIds));

            return await BuildDtoAsync(name);
        }

        // =====================================================================
        // UPDATE: make the rows match the selected machine types
        // =====================================================================

        public async Task<NewOperationDto> UpdateAsync(string id, NewUpdateOperationDto dto)
        {
            var op = await _repo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Operation {id} not found");

            var group = await GroupOfAsync(op.OpName);
            if (group.Count == 0) group.Add(op);

            var groupIds = group.Select(r => (r.OpMId ?? string.Empty).Trim())
                                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var newName = dto.OpName.Trim();

            // Duplicate-name check only when the name changed; rows of this operation are ignored.
            if (NameKey(newName) != NameKey(op.OpName))
            {
                var clash = (await _repo.GetAllAsync())
                    .Any(r => NameKey(r.OpName) == NameKey(newName)
                              && !groupIds.Contains((r.OpMId ?? string.Empty).Trim()));
                if (clash)
                    throw new InvalidOperationException($"Operation '{newName}' already exists");
            }

            var requested = Requested(dto.MachineTypes, dto.MachineType).ToList();

            List<string>? typeIds = null;
            try
            {
                typeIds = await ResolveMachineTypesAsync(requested);
            }
            catch (InvalidOperationException) when (
                group.Count == 1 &&
                requested.Count == 1 &&
                !string.IsNullOrWhiteSpace(op.MachineType) &&
                string.Equals(requested[0]?.Trim(), op.MachineType.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                // Legacy value that no longer resolves and was NOT changed by the user: keep it so old rows stay editable.
            }
            typeIds ??= new List<string> { op.MachineType!.Trim() };

            await SyncRowsAsync(group, typeIds, newName, dto.OpSam, dto.OpRate, dto.OpOperatorReq);

            return await BuildDtoAsync(newName);
        }

        /// <summary>
        /// Makes the operation's rows match the wanted machine types and NEVER deletes a row that
        /// model operations point at (such rows are re-typed instead).
        /// </summary>
        private async Task SyncRowsAsync(List<NewOperationMaster> rows, List<string> typeIds,
                                         string name, decimal sam, decimal rate, decimal operatorReq)
        {
            // Rank: rows used by models first (they must survive), then oldest first (Ordered() is stable).
            var usage = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rows)
                usage[(r.OpMId ?? string.Empty).Trim()] = await _repo.GetModelUsageCountAsync(r.OpMId);

            var ranked = rows.OrderByDescending(r => usage[(r.OpMId ?? string.Empty).Trim()] > 0).ToList();

            var referenced = ranked.Count(r => usage[(r.OpMId ?? string.Empty).Trim()] > 0);
            if (referenced > typeIds.Count)
                throw new InvalidOperationException(
                    $"This operation is referenced by models through {referenced} separate machine-type entries; " +
                    $"please select at least {referenced} machine types.");

            var survivors = ranked.Take(typeIds.Count).ToList();
            var toDelete = ranked.Skip(typeIds.Count).ToList();
            var free = new List<string>(typeIds);

            // 1) a surviving row that already has a wanted type keeps it
            var needType = new List<NewOperationMaster>();
            foreach (var r in survivors)
            {
                var same = free.FirstOrDefault(t => TypeKey(t) == TypeKey(r.MachineType));
                if (same != null)
                {
                    free.Remove(same);
                    r.MachineType = same;
                }
                else
                {
                    needType.Add(r);
                }
            }

            // 2) the other surviving rows are re-typed to the remaining wanted types
            foreach (var r in needType)
            {
                r.MachineType = free[0];
                free.RemoveAt(0);
            }

            // 3) write survivors (shared fields are kept identical on every row)
            foreach (var r in survivors)
            {
                r.OpName = name;
                r.OpSam = sam;
                r.OpRate = rate;
                r.OpOperatorReq = operatorReq;
                await _repo.UpdateAsync(r);
            }

            // 4) more types than rows: add rows
            foreach (var typeId in free)
            {
                await _repo.CreateAsync(new NewOperationMaster
                {
                    OpName = name,
                    OpSam = sam,
                    OpRate = rate,
                    MachineType = typeId,
                    OpOperatorReq = operatorReq
                });
            }

            // 5) fewer types than rows: remove the spare (unused) rows
            foreach (var r in toDelete)
                await _repo.DeleteAsync(r.OpMId);
        }

        // =====================================================================
        // DELETE: removes every row of the operation
        // =====================================================================

        public async Task DeleteAsync(string id)
        {
            var op = await _repo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Operation {id} not found");

            var group = await GroupOfAsync(op.OpName);
            if (group.Count == 0) group.Add(op);

            var usage = await UsageAsync(group);
            if (usage > 0)
                throw new InvalidOperationException(
                    $"Operation '{op.OpName?.Trim()}' is used by {usage} model mapping(s) and cannot be deleted");

            foreach (var r in group)
                await _repo.DeleteAsync(r.OpMId);
        }

        // =====================================================================
        // HELPERS
        // =====================================================================

        private async Task<Dictionary<string, string>> TypeNamesAsync() =>
            (await _repo.GetMachineTypesAsync())
                .GroupBy(t => TypeKey(t.TypeId))
                .ToDictionary(g => g.Key, g => (g.First().TypeName ?? string.Empty).Trim());

        /// <summary>All rows of one operation (matched by name), primary row first.</summary>
        private async Task<List<NewOperationMaster>> GroupOfAsync(string? name)
        {
            var key = NameKey(name);
            return Ordered((await _repo.GetAllAsync()).Where(r => NameKey(r.OpName) == key));
        }

        private async Task<int> UsageAsync(IEnumerable<NewOperationMaster> rows)
        {
            var total = 0;
            foreach (var r in rows)
                total += await _repo.GetModelUsageCountAsync(r.OpMId);
            return total;
        }

        private async Task<NewOperationDto> BuildDtoAsync(string? name)
        {
            var group = await GroupOfAsync(name);
            if (group.Count == 0)
                throw new KeyNotFoundException($"Operation '{name}' not found");

            var dto = Map(group[0], TypesOf(group, await TypeNamesAsync()));
            dto.ModelUsageCount = await UsageAsync(group);
            return dto;
        }

        /// <summary>Uses MachineTypes when provided, otherwise falls back to the legacy single MachineType.</summary>
        private static IEnumerable<string?> Requested(IEnumerable<string>? list, string? single) =>
            list != null && list.Any(s => !string.IsNullOrWhiteSpace(s))
                ? list
                : new[] { single };

        private async Task<List<string>> ResolveMachineTypesAsync(IEnumerable<string?> inputs)
        {
            var wanted = inputs
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (wanted.Count == 0)
                throw new InvalidOperationException("At least one machine type is required");

            var types = (await _repo.GetMachineTypesAsync()).ToList();
            var result = new List<string>();

            foreach (var input in wanted)
            {
                var key = TypeKey(input);

                var match =
                    types.FirstOrDefault(t => string.Equals(TypeKey(t.TypeId), key, StringComparison.OrdinalIgnoreCase))
                    ?? types.FirstOrDefault(t => string.Equals(t.TypeName?.Trim(), input, StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidOperationException($"Machine type '{input}' does not exist");

                var id = match.TypeId.Trim();
                if (!result.Contains(id, StringComparer.OrdinalIgnoreCase))
                    result.Add(id);
            }

            return result;
        }

        private static NewOperationDto Map(NewOperationMaster op, List<NewMachineTypeLookupDto> types) => new()
        {
            OpMId = op.OpMId,
            OpName = op.OpName,
            OpSam = op.OpSam,
            OpRate = op.OpRate,
            MachineType = op.MachineType?.Trim(),
            MachineTypes = types,
            MachineTypeName = types.Count > 0
                ? string.Join(", ", types.Select(t => t.TypeName))
                : op.MachineTypeName,
            OpOperatorReq = op.OpOperatorReq,
            CreatedDate = op.CreatedDate
        };
    }
}
