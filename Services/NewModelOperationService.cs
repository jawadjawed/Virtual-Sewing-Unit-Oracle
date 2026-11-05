//using Virtual_Sweing_Unit_Web_Based.Data.Repository;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;
//using Virtual_Sweing_Unit_Web_Based.Repositories;

//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public interface INewModelOperationService
//    {
//        Task<IEnumerable<NewModelOperationDto>> GetByModelAsync(string mdlMstrId);
//        Task<NewModelOperationDto> CreateAsync(NewCreateModelOperationDto dto, string? username);
//        Task<NewModelOperationDto> UpdateAsync(string mdlOpId, NewUpdateModelOperationDto dto, string? username);
//        Task DeleteAsync(string mdlOpId);
//        // IModelOperationService
//        Task<IEnumerable<NewOperationDto>> GetAvailableOperationsAsync(string mdlMstrId);
//    }
//    public class NewModelOperationService : INewModelOperationService
//    {
//        private readonly INewModelOperationRepository _repo;
//        private readonly INewOperationRepository _operationRepo;
//        private readonly IModelRepository _modelRepo;
//        private readonly ILogger<NewModelOperationService> _logger;

//        public NewModelOperationService(
//            INewModelOperationRepository repo,
//            INewOperationRepository operationRepo,
//            IModelRepository modelRepo,
//            ILogger<NewModelOperationService> logger)
//        {
//            _repo = repo;
//            _operationRepo = operationRepo;
//            _modelRepo = modelRepo;
//            _logger = logger;
//        }

//        public async Task<IEnumerable<NewOperationDto>> GetAvailableOperationsAsync(string mdlMstrId)
//        {
//            var ops = await _operationRepo.GetAllAsync();
//            return ops.Select(o => new NewOperationDto
//            {
//                OpMId = o.OpMId,
//                OpName = o.OpName,
//                OpSam = o.OpSam,
//                OpRate = o.OpRate,
//                MachineType = o.MachineType,
//                MachineTypeName = o.MachineTypeName,
//                OpOperatorReq = o.OpOperatorReq,
//                CreatedDate = o.CreatedDate
//            }).ToList();
//        }

//        public async Task<IEnumerable<NewModelOperationDto>> GetByModelAsync(string mdlMstrId)
//        {
//            var rows = await _repo.GetEnrichedByModelAsync(mdlMstrId);
//            return rows.Select(Map).ToList();
//        }

//        public async Task<NewModelOperationDto> CreateAsync(NewCreateModelOperationDto dto, string? username)
//        {
//            if (!await _modelRepo.MasterExistsAsync(dto.MdlMstrId))
//                throw new KeyNotFoundException($"Model {dto.MdlMstrId} not found");

//            // Operation master supplies defaults; per-model overrides win when provided.
//            var opMaster = await _operationRepo.GetByIdAsync(dto.OpMId)
//                ?? throw new KeyNotFoundException($"Operation {dto.OpMId} not found");

//            var entity = new NewModelOperation
//            {
//                MdlMstrId = dto.MdlMstrId,
//                OpMId = dto.OpMId,
//                SeqOrdr = dto.SeqOrdr ?? await _repo.GetNextSeqAsync(dto.MdlMstrId),
//                OpSam = dto.OpSam ?? opMaster.OpSam,
//                OpRate = dto.OpRate ?? opMaster.OpRate,
//                OpOperatorReq = dto.OpOperatorReq ?? opMaster.OpOperatorReq,
//                Username = Truncate(username, 10)
//            };

//            var created = await _repo.CreateAsync(entity);
//            _logger.LogInformation("Model {MdlMstrId} + operation {OpMId} mapped as {MdlOpId} by {User}",
//                dto.MdlMstrId, dto.OpMId, created.MdlOpId, username);

//            return new NewModelOperationDto
//            {
//                MdlOpId = created.MdlOpId,
//                MdlMstrId = created.MdlMstrId,
//                OpMId = created.OpMId,
//                OpName = opMaster.OpName,
//                MachineType = opMaster.MachineType,
//                MachineTypeName = opMaster.MachineTypeName,
//                SeqOrdr = created.SeqOrdr,
//                OpSam = created.OpSam,
//                OpRate = created.OpRate,
//                OpOperatorReq = created.OpOperatorReq,
//                IsActive = true,
//                CreatedDate = created.CreatedDate,
//                Username = created.Username
//            };
//        }

//        public async Task<NewModelOperationDto> UpdateAsync(string mdlOpId, NewUpdateModelOperationDto dto, string? username)
//        {
//            var entity = await _repo.GetByIdAsync(mdlOpId)
//                ?? throw new KeyNotFoundException($"Model operation {mdlOpId} not found");

//            entity.SeqOrdr = dto.SeqOrdr;
//            entity.OpSam = dto.OpSam;
//            entity.OpRate = dto.OpRate;
//            entity.OpOperatorReq = dto.OpOperatorReq;
//            entity.IsActive = dto.IsActive ? "1" : "0";
//            entity.Username = Truncate(username, 10);

//            await _repo.UpdateAsync(entity);

//            var opMaster = await _operationRepo.GetByIdAsync(entity.OpMId);
//            return new NewModelOperationDto
//            {
//                MdlOpId = entity.MdlOpId,
//                MdlMstrId = entity.MdlMstrId,
//                OpMId = entity.OpMId,
//                OpName = opMaster?.OpName ?? "",
//                MachineType = opMaster?.MachineType,
//                MachineTypeName = opMaster?.MachineTypeName,
//                SeqOrdr = entity.SeqOrdr,
//                OpSam = entity.OpSam,
//                OpRate = entity.OpRate,
//                OpOperatorReq = entity.OpOperatorReq,
//                IsActive = entity.IsActive == "1",
//                CreatedDate = entity.CreatedDate,
//                Username = entity.Username
//            };
//        }

//        public async Task DeleteAsync(string mdlOpId) => await _repo.DeleteAsync(mdlOpId);

//        private static NewModelOperationDto Map(NewModelOperationEnriched r) => new()
//        {
//            MdlOpId = r.MdlOpId,
//            MdlMstrId = r.MdlMstrId,
//            ModelCode = r.ModelCode,
//            ModelName = r.ModelName,
//            OpMId = r.OpMId,
//            OpName = r.OpName,
//            MachineType = r.MachineType,
//            MachineTypeName = r.MachineTypeName,
//            SeqOrdr = r.SeqOrdr,
//            OpSam = r.OpSam,
//            OpRate = r.OpRate,
//            OpOperatorReq = r.OpOperatorReq,
//            IsActive = r.IsActive == "1",
//            CreatedDate = r.CreatedDate,
//            Username = r.Username
//        };

//        private static string? Truncate(string? value, int max) =>
//            string.IsNullOrEmpty(value) ? value : value[..Math.Min(value.Length, max)];
//    }
//}
using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;
using Virtual_Sweing_Unit_Web_Based.Repositories;
using static Virtual_Sweing_Unit_Web_Based.Services.OperationRows;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface INewModelOperationService
    {
        Task<IEnumerable<NewModelOperationDto>> GetByModelAsync(string mdlMstrId);
        Task<NewModelOperationDto> CreateAsync(NewCreateModelOperationDto dto, string? username);
        Task<NewModelOperationDto> UpdateAsync(string mdlOpId, NewUpdateModelOperationDto dto, string? username);
        Task DeleteAsync(string mdlOpId);
        Task<IEnumerable<NewOperationDto>> GetAvailableOperationsAsync(string mdlMstrId);
    }

    public class NewModelOperationService : INewModelOperationService
    {
        // FIX: was IModelOperationRepository (the OLD repository) -> caused all the CS1061 / CS1503 errors
        private readonly INewModelOperationRepository _repo;
        private readonly INewOperationRepository _operationRepo;
        private readonly IModelRepository _modelRepo;
        private readonly ILogger<NewModelOperationService> _logger;

        public NewModelOperationService(
            INewModelOperationRepository repo,
            INewOperationRepository operationRepo,
            IModelRepository modelRepo,
            ILogger<NewModelOperationService> logger)
        {
            _repo = repo;
            _operationRepo = operationRepo;
            _modelRepo = modelRepo;
            _logger = logger;
        }

        // ------------------------------------------------------------------
        // Operation library (one item per operation, all machine types merged)
        // ------------------------------------------------------------------
        public async Task<IEnumerable<NewOperationDto>> GetAvailableOperationsAsync(string mdlMstrId)
        {
            var all = (await _operationRepo.GetAllAsync()).ToList();

            return all
                .GroupBy(r => NameKey(r.OpName))
                .Select(g =>
                {
                    var rows = Ordered(g);
                    var primary = rows[0];
                    var types = TypesOf(rows);
                    return new NewOperationDto
                    {
                        OpMId = primary.OpMId,
                        OpName = primary.OpName,
                        OpSam = primary.OpSam,
                        OpRate = primary.OpRate,
                        MachineType = primary.MachineType?.Trim(),
                        MachineTypes = types,
                        MachineTypeName = types.Count > 0
                            ? string.Join(", ", types.Select(t => t.TypeName))
                            : primary.MachineTypeName,
                        OpOperatorReq = primary.OpOperatorReq,
                        CreatedDate = primary.CreatedDate
                    };
                })
                .ToList();
        }

        // ------------------------------------------------------------------
        // Model operations
        // ------------------------------------------------------------------
        public async Task<IEnumerable<NewModelOperationDto>> GetByModelAsync(string mdlMstrId)
        {
            var rows = await _repo.GetEnrichedByModelAsync(mdlMstrId);
            var dtos = rows.Select(Map).ToList();
            if (dtos.Count == 0) return dtos;

            // The enriched row only knows the machine type of the ONE operation row it points at;
            // show every allowed type of the operation instead.
            var labelOf = await TypeLabelResolverAsync();
            foreach (var d in dtos)
                d.MachineTypeName = labelOf(d.OpMId) ?? d.MachineTypeName;

            return dtos;
        }

        public async Task<NewModelOperationDto> CreateAsync(NewCreateModelOperationDto dto, string? username)
        {
            if (!await _modelRepo.MasterExistsAsync(dto.MdlMstrId))
                throw new KeyNotFoundException($"Model {dto.MdlMstrId} not found");

            // Operation master supplies defaults; per-model overrides win when provided.
            var opMaster = await _operationRepo.GetByIdAsync(dto.OpMId)
                ?? throw new KeyNotFoundException($"Operation {dto.OpMId} not found");

            var entity = new NewModelOperation
            {
                MdlMstrId = dto.MdlMstrId,
                OpMId = dto.OpMId,
                SeqOrdr = dto.SeqOrdr ?? await _repo.GetNextSeqAsync(dto.MdlMstrId),
                OpSam = dto.OpSam ?? opMaster.OpSam,
                OpRate = dto.OpRate ?? opMaster.OpRate,
                OpOperatorReq = dto.OpOperatorReq ?? opMaster.OpOperatorReq,
                Username = Truncate(username, 10)
            };

            var created = await _repo.CreateAsync(entity);
            _logger.LogInformation("Model {MdlMstrId} + operation {OpMId} mapped as {MdlOpId} by {User}",
                dto.MdlMstrId, dto.OpMId, created.MdlOpId, username);

            var labelOf = await TypeLabelResolverAsync();

            return new NewModelOperationDto
            {
                MdlOpId = created.MdlOpId,
                MdlMstrId = created.MdlMstrId,
                OpMId = created.OpMId,
                OpName = opMaster.OpName,
                MachineType = opMaster.MachineType,
                MachineTypeName = labelOf(created.OpMId) ?? opMaster.MachineTypeName,
                SeqOrdr = created.SeqOrdr,
                OpSam = created.OpSam,
                OpRate = created.OpRate,
                OpOperatorReq = created.OpOperatorReq,
                IsActive = true,
                CreatedDate = created.CreatedDate,
                Username = created.Username
            };
        }

        public async Task<NewModelOperationDto> UpdateAsync(string mdlOpId, NewUpdateModelOperationDto dto, string? username)
        {
            var entity = await _repo.GetByIdAsync(mdlOpId)
                ?? throw new KeyNotFoundException($"Model operation {mdlOpId} not found");

            entity.SeqOrdr = dto.SeqOrdr;
            entity.OpSam = dto.OpSam;
            entity.OpRate = dto.OpRate;
            entity.OpOperatorReq = dto.OpOperatorReq;
            entity.IsActive = dto.IsActive ? "1" : "0";
            entity.Username = Truncate(username, 10);

            await _repo.UpdateAsync(entity);

            var opMaster = await _operationRepo.GetByIdAsync(entity.OpMId);
            var labelOf = await TypeLabelResolverAsync();

            return new NewModelOperationDto
            {
                MdlOpId = entity.MdlOpId,
                MdlMstrId = entity.MdlMstrId,
                OpMId = entity.OpMId,
                OpName = opMaster?.OpName ?? "",
                MachineType = opMaster?.MachineType,
                MachineTypeName = labelOf(entity.OpMId) ?? opMaster?.MachineTypeName,
                SeqOrdr = entity.SeqOrdr,
                OpSam = entity.OpSam,
                OpRate = entity.OpRate,
                OpOperatorReq = entity.OpOperatorReq,
                IsActive = entity.IsActive == "1",
                CreatedDate = entity.CreatedDate,
                Username = entity.Username
            };
        }

        public async Task DeleteAsync(string mdlOpId) => await _repo.DeleteAsync(mdlOpId);

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// Returns a function: operation row id -> "TypeA, TypeB" (all machine types of that operation),
        /// or null when the operation is unknown.
        /// </summary>
        private async Task<Func<string?, string?>> TypeLabelResolverAsync()
        {
            var all = (await _operationRepo.GetAllAsync()).ToList();

            var nameOf = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in all)
                nameOf.TryAdd((r.OpMId ?? string.Empty).Trim(), NameKey(r.OpName));

            var typesByName = all
                .GroupBy(r => NameKey(r.OpName))
                .ToDictionary(g => g.Key, g => TypesOf(g));

            return opMId =>
            {
                if (opMId != null
                    && nameOf.TryGetValue(opMId.Trim(), out var key)
                    && typesByName.TryGetValue(key, out var types)
                    && types.Count > 0)
                {
                    return string.Join(", ", types.Select(t => t.TypeName));
                }
                return null;
            };
        }

        private static NewModelOperationDto Map(NewModelOperationEnriched r) => new()
        {
            MdlOpId = r.MdlOpId,
            MdlMstrId = r.MdlMstrId,
            ModelCode = r.ModelCode,
            ModelName = r.ModelName,
            OpMId = r.OpMId,
            OpName = r.OpName,
            MachineType = r.MachineType,
            MachineTypeName = r.MachineTypeName,
            SeqOrdr = r.SeqOrdr,
            OpSam = r.OpSam,
            OpRate = r.OpRate,
            OpOperatorReq = r.OpOperatorReq,
            IsActive = r.IsActive == "1",
            CreatedDate = r.CreatedDate,
            Username = r.Username
        };

        private static string? Truncate(string? value, int max) =>
            string.IsNullOrEmpty(value) ? value : value[..Math.Min(value.Length, max)];
    }
}