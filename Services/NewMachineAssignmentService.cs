

using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;
using Virtual_Sweing_Unit_Web_Based.Repositories;
using static Virtual_Sweing_Unit_Web_Based.Services.OperationRows;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface INewMachineAssignmentService
    {
        Task<IEnumerable<NewMachineAssignmentDto>> GetAssignmentsAsync(string asgId);

        Task<IEnumerable<NewAvailableMachineDto>> GetAvailableMachinesAsync(string asgId, string? mdlOpId);

        Task<NewMachineAssignmentDto> AssignAsync(NewAssignMachineDto dto);
        Task UnassignAsync(string mlomId);
        Task<MachineAssignmentSearchDto?> SearchMachineAssignmentAsync(string machineTagNo);
    }

    public class NewMachineAssignmentService : INewMachineAssignmentService
    {
        private readonly INewMachineAssignmentRepository _repo;
        private readonly INewModelOperationRepository _modelOpRepo;
        private readonly INewOperationRepository _operationRepo;
        private readonly IModelRepository _modelRepo;
        private readonly ILogger<NewMachineAssignmentService> _logger;

        public NewMachineAssignmentService(
            INewMachineAssignmentRepository repo,
            INewModelOperationRepository modelOpRepo,
            INewOperationRepository operationRepo,
            IModelRepository modelRepo,
            ILogger<NewMachineAssignmentService> logger)
        {
            _repo = repo;
            _modelOpRepo = modelOpRepo;
            _operationRepo = operationRepo;
            _modelRepo = modelRepo;
            _logger = logger;
        }

        public async Task<IEnumerable<NewMachineAssignmentDto>> GetAssignmentsAsync(string asgId)
        {
            var rows = await _repo.GetByAssignmentAsync(asgId);
            return rows.Select(Map).ToList();
        }

        public async Task<IEnumerable<NewAvailableMachineDto>> GetAvailableMachinesAsync(string asgId, string? mdlOpId)
        {
            // Validate the line assignment exists (model must be on a line first)
            if (await _modelRepo.GetAssignmentByIdAsync(asgId) == null)
                throw new KeyNotFoundException($"Line assignment {asgId} not found — assign the model to a line first");

            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(mdlOpId))
            {
                var modelOp = await _modelOpRepo.GetByIdAsync(mdlOpId)
                    ?? throw new KeyNotFoundException($"Model operation {mdlOpId} not found");
                allowed = await GetAllowedTypeKeysAsync(modelOp.OpMId);
            }

            // All free machines on the line (null = no repository-side type filter) ...
            var machines = await _repo.GetAvailableMachinesAsync(asgId, null);

            var result = machines.Select(m => new NewAvailableMachineDto
            {
                MachineId = m.MachineId,
                MachineName = m.MachineName,
                MachineModel = m.MachineModel,
                MachineTagNo = m.MachineTagNo,
                MachineCategory = m.MachineCategory,
                TypeId = m.TypeId,
                CurrentId = m.CurrentId,
                TypeMatches = allowed.Count > 0 && allowed.Contains(TypeKey(m.TypeId))
            });

            // ... but when an operation is selected, ONLY machines of its allowed types are returned,
            // so the user never sees machines they cannot assign.
            // (If the operation has no machine type at all, nothing can be matched, so the list is left unfiltered.)
            if (allowed.Count > 0)
                result = result.Where(m => m.TypeMatches);

            return result
                .OrderBy(m => m.MachineName)
                .ToList();
        }

        public async Task<NewMachineAssignmentDto> AssignAsync(NewAssignMachineDto dto)
        {
            if (dto.IsAddMch != "0" && dto.IsAddMch != "1")
                throw new InvalidOperationException("Invalid machine assignment type.");
            var assignment = await _modelRepo.GetAssignmentByIdAsync(dto.AsgId)
                ?? throw new KeyNotFoundException($"Line assignment {dto.AsgId} not found — assign the model to a line first");

            var modelOp = await _modelOpRepo.GetByIdAsync(dto.MdlOpId)
                ?? throw new KeyNotFoundException($"Model operation {dto.MdlOpId} not found");

            if (!string.Equals(modelOp.MdlMstrId, assignment.ModelMasterId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("This operation does not belong to the model assigned on the selected line.");

            var opMaster = await _operationRepo.GetByIdAsync(modelOp.OpMId);

            // Exactly ONE machine per model-operation on this line assignment
            //var existing = await _repo.GetByAssignmentAsync(dto.AsgId);
            //if (existing.Any(a => string.Equals(a.MdlOpId?.Trim(), dto.MdlOpId.Trim(), StringComparison.OrdinalIgnoreCase)))
            //    throw new InvalidOperationException("This operation already has a machine assigned. Unassign it first.");

            // Validate BEFORE inserting: the machine must be free on this line ...
            var free = await _repo.GetAvailableMachinesAsync(dto.AsgId, null);
            var machine = free.FirstOrDefault(m => string.Equals(m.MachineId, dto.MachineId, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("This machine is not free on the line.");

            // ... and be ONE of the machine types the operation allows
            var allowed = await GetAllowedTypeKeysAsync(modelOp.OpMId);
            if (allowed.Count > 0 && !allowed.Contains(TypeKey(machine.TypeId)))
                throw new InvalidOperationException("This machine's type is not one of the machine types this operation allows.");

            var created = await _repo.AssignAsync(new ModelOperationMachine
            {
                AsgId = dto.AsgId,
                MdlOpId = dto.MdlOpId,
                MachineId = dto.MachineId,
                IsAddMch = dto.IsAddMch
            });

            return new NewMachineAssignmentDto
            {
                MlomId = created.MlomId,
                AsgId = created.AsgId,
                MdlOpId = created.MdlOpId,
                SeqOrdr = modelOp.SeqOrdr,
                OpName = opMaster?.OpName ?? "",
                MachineId = created.MachineId,
                CreatedDate = created.CreatedDate,
                IsAddMch = created.IsAddMch
            };
        }

        public async Task UnassignAsync(string mlomId) => await _repo.UnassignAsync(mlomId);

        public async Task<MachineAssignmentSearchDto?> SearchMachineAssignmentAsync(string machineTagNo)
        {
            if (string.IsNullOrWhiteSpace(machineTagNo))
                throw new ArgumentException("Machine ID is required.");

            return await _repo.SearchMachineAssignmentAsync(machineTagNo.Trim());
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// Allowed machine types of an operation = the distinct MACHINE_TYPE values of all rows
        /// that share the operation's name (one row per machine type).
        /// </summary>
        private async Task<HashSet<string>> GetAllowedTypeKeysAsync(string opMId)
        {
            var all = (await _operationRepo.GetAllAsync()).ToList();
            var me = all.FirstOrDefault(r =>
                string.Equals(r.OpMId?.Trim(), opMId.Trim(), StringComparison.OrdinalIgnoreCase));

            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (me == null) return result;

            var key = NameKey(me.OpName);
            foreach (var r in all.Where(r => NameKey(r.OpName) == key))
            {
                var t = TypeKey(r.MachineType);
                if (t.Length > 0) result.Add(t);
            }
            return result;
        }

        private static NewMachineAssignmentDto Map(MachineAssignmentEnriched r) => new()
        {
            MlomId = r.MlomId,
            AsgId = r.AsgId,
            MdlOpId = r.MdlOpId,
            SeqOrdr = r.SeqOrdr,
            OpName = r.OpName,
            MachineId = r.MachineId,
            MachineName = r.MachineName,
            MachineTagNo = r.MachineTagNo,
            MachineModel = r.MachineModel,
            CreatedDate = r.CreatedDate,
            IsAddMch = r.IsAddMch
        };
    }
}