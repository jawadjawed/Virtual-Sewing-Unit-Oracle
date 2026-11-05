public class ModelOperationFilterCriteriaDto
{
    public int? ModelMasterId { get; set; }  // Nullable int for API
    public int? OperationId { get; set; }
    public string? SearchTerm { get; set; }
    public bool? IsActive { get; set; }

    // Helper to convert to repository-friendly format
    public ModelOperationFilterCriteriaDto ToRepositoryFilter()
    {
        return new ModelOperationFilterCriteriaDto
        {
            ModelMasterId = ModelMasterId,  // Keep as int?; repository handles conversion
            OperationId = OperationId,
            SearchTerm = SearchTerm,
            IsActive = IsActive
        };
    }
}