using Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation;

public interface IModelOperationService
{
    Task<IEnumerable<ModelOperationMappingDto>> GetAllMappingsAsync(ModelOperationFilterCriteriaDto filter);
    Task<ModelOperationMappingDto> GetMappingByIdAsync(int mapId);
    Task<ProductionModelWithOperationsDto> GetModelWithOperationsAsync(int modelMasterId);
    Task<ModelOperationMappingDto> CreateMappingAsync(CreateModelOperationMappingDto dto);
    Task<bool> CreateBulkMappingsAsync(BulkCreateModelOperationMappingDto dto);
    Task UpdateSequenceAsync(int mapId, int sequenceOrder);
    Task ToggleMappingStatusAsync(int mapId); // old
    Task DeleteMappingAsync(int mapId); // old
    Task<IEnumerable<AvailableOperationForMappingDto>> GetAvailableOperationsAsync(int modelMasterId);
    Task ReorderOperationsAsync(int modelMasterId, List<int> orderedMapIds); // old

    // New methods
    Task DeleteByModelAndOperationAsync(int modelMasterId, int operationId);
    Task ToggleMappingStatusByOperationAsync(int modelMasterId, int operationId, bool activate);
    Task ReorderOperationsByOperationIdsAsync(int modelMasterId, List<int> orderedOperationIds);
}