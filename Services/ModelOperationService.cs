using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation;
using Virtual_Sweing_Unit_Web_Based.Repositories;
using Virtual_Sweing_Unit_Web_Based.Services;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class ModelOperationService : IModelOperationService
    {
        private readonly IModelOperationRepository _repository;
        private readonly IModelRepository _modelRepository;
        private readonly IOperationService _operationService;
        private readonly ILogger<ModelOperationService> _logger;

        public ModelOperationService(
            IModelOperationRepository repository,
            IModelRepository modelRepository,
            IOperationService operationService,
            ILogger<ModelOperationService> logger)
        {
            _repository = repository;
            _modelRepository = modelRepository;
            _operationService = operationService;
            _logger = logger;
        }

        public async Task<IEnumerable<ModelOperationMappingDto>> GetAllMappingsAsync(ModelOperationFilterCriteriaDto filter)
        {
            return await _repository.GetAllAsync(filter);
        }

        public async Task<ModelOperationMappingDto> GetMappingByIdAsync(int mapId)
        {
            var mapping = await _repository.GetByIdAsync(mapId);
            if (mapping == null)
                throw new KeyNotFoundException($"Mapping with ID {mapId} not found");
            return mapping;
        }

        public async Task<ProductionModelWithOperationsDto> GetModelWithOperationsAsync(int modelMasterId)
        {
            var stringModelId = modelMasterId.ToString();
            var model = await _modelRepository.GetMasterByIdAsync(stringModelId);
            if (model == null)
                throw new KeyNotFoundException($"Model master with ID {modelMasterId} not found");

            var operations = await _repository.GetByModelMasterIdAsync(modelMasterId);

            return new ProductionModelWithOperationsDto
            {
                ModelMasterId = modelMasterId,
                ModelCode = model.ModelCode,
                ModelName = model.ModelName,
                ModelDescription = model.ModelDescription,
                Category = model.Category,
                IsActive = model.IsActive == "1",
                Operations = operations.Select(o => new ModelOperationDetailItemDto
                {
                    MapId = o.MapId,
                    OperationId = o.OperationId,
                    OperationName = o.OperationName,
                    OperationSam = o.OperationSam,
                    OperationRate = o.OperationRate,
                    MachineName = o.MachineName,
                    SequenceOrder = o.SequenceOrder ?? 0,
                    IsActive = o.IsActive
                }).ToList()
            };
        }

        public async Task<ModelOperationMappingDto> CreateMappingAsync(CreateModelOperationMappingDto dto)
        {
            var stringModelId = dto.ModelMasterId.ToString();
            var model = await _modelRepository.GetMasterByIdAsync(stringModelId);
            if (model == null)
                throw new KeyNotFoundException($"Model master with ID {dto.ModelMasterId} not found");
            var operation = await _operationService.GetByIdAsync(dto.OperationId);
            if (operation == null)
                throw new KeyNotFoundException($"Operation with ID {dto.OperationId} not found");

            // Call repository's transactional create with lock
            return await _repository.CreateWithLockAsync(dto);
        }

        public async Task<bool> CreateBulkMappingsAsync(BulkCreateModelOperationMappingDto dto)
        {
            var stringModelId = dto.ModelMasterId.ToString();
            var model = await _modelRepository.GetMasterByIdAsync(stringModelId);
            if (model == null)
                throw new KeyNotFoundException($"Model master with ID {dto.ModelMasterId} not found");

            var newOperationIds = new List<int>();
            foreach (var opId in dto.OperationIds)
            {
                if (!await _repository.ExistsAsync(dto.ModelMasterId, opId))
                    newOperationIds.Add(opId);
            }

            if (newOperationIds.Count == 0)
                return false;

            dto.OperationIds = newOperationIds;
            return await _repository.CreateBulkWithLockAsync(dto);
        }

        public async Task UpdateSequenceAsync(int mapId, int sequenceOrder)
        {
            await _repository.UpdateSequenceAsync(mapId, sequenceOrder);
            _logger.LogInformation("Updated sequence for mapping {MapId} to {SequenceOrder}", mapId, sequenceOrder);
        }

        public async Task ToggleMappingStatusAsync(int mapId)
        {
            await _repository.ToggleActiveAsync(mapId);
            _logger.LogInformation("Toggled status for mapping {MapId}", mapId);
        }

        public async Task DeleteMappingAsync(int mapId)
        {
            await _repository.DeleteAsync(mapId);
            _logger.LogInformation("Deleted mapping {MapId}", mapId);
        }

        public async Task<IEnumerable<AvailableOperationForMappingDto>> GetAvailableOperationsAsync(int modelMasterId)
        {
            return await _repository.GetAvailableOperationsAsync(modelMasterId);
        }

        public async Task ReorderOperationsAsync(int modelMasterId, List<int> orderedMapIds)
        {
            for (int i = 0; i < orderedMapIds.Count; i++)
            {
                await _repository.UpdateSequenceAsync(orderedMapIds[i], i + 1);
            }
            _logger.LogInformation("Reordered {Count} operations for model master {ModelMasterId}", orderedMapIds.Count, modelMasterId);
        }

        // ========== NEW METHODS ==========

        public async Task DeleteByModelAndOperationAsync(int modelMasterId, int operationId)
        {
            await _repository.DeleteByModelAndOperationAsync(modelMasterId, operationId);
            _logger.LogInformation("Removed mapping for model {ModelMasterId} op {OperationId}", modelMasterId, operationId);
        }

        public async Task ToggleMappingStatusByOperationAsync(int modelMasterId, int operationId, bool activate)
        {
            await _repository.SetActiveByOperationAsync(modelMasterId, operationId, activate);
            _logger.LogInformation("Set active={Activate} for model {ModelMasterId} op {OperationId}", activate, modelMasterId, operationId);
        }

        public async Task ReorderOperationsByOperationIdsAsync(int modelMasterId, List<int> orderedOperationIds)
        {
            for (int i = 0; i < orderedOperationIds.Count; i++)
            {
                await _repository.UpdateSequenceByOperationAsync(modelMasterId, orderedOperationIds[i], i + 1);
            }
            _logger.LogInformation("Reordered {Count} operations by operation IDs for model master {ModelMasterId}", orderedOperationIds.Count, modelMasterId);
        }
    }
}