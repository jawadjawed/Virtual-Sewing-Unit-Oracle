// Repositories/Interfaces/IModelOperationRepository.cs
using Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation;

public interface IModelOperationRepository
{
    // Existing methods
    Task<IEnumerable<ModelOperationMappingDto>> GetAllAsync(ModelOperationFilterCriteriaDto filter);
    Task<ModelOperationMappingDto?> GetByIdAsync(int mapId);
    Task<IEnumerable<ModelOperationMappingDto>> GetByModelMasterIdAsync(int modelMasterId);
    Task<IEnumerable<ModelOperationMappingDto>> GetByOperationIdAsync(int operationId);
    Task<ModelOperationMappingDto> CreateAsync(CreateModelOperationMappingDto dto);
    Task<bool> CreateBulkAsync(BulkCreateModelOperationMappingDto dto);
    Task UpdateSequenceAsync(int mapId, int sequenceOrder);
    Task ToggleActiveAsync(int mapId);
    Task DeleteAsync(int mapId);
    Task<bool> ExistsAsync(int modelMasterId, int operationId);
    Task<int> GetNextSequenceOrderAsync(int modelMasterId);
    Task<IEnumerable<AvailableOperationForMappingDto>> GetAvailableOperationsAsync(int modelMasterId);

    // New methods (add exactly these)
    Task<ModelOperationMappingDto> CreateWithLockAsync(CreateModelOperationMappingDto dto);
    Task<bool> CreateBulkWithLockAsync(BulkCreateModelOperationMappingDto dto);
    Task DeleteByModelAndOperationAsync(int modelMasterId, int operationId);
    Task SetActiveByOperationAsync(int modelMasterId, int operationId, bool activate);
    Task UpdateSequenceByOperationAsync(int modelMasterId, int operationId, int sequenceOrder);
}