namespace Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces
{
   
    public interface INewModelAssignmentRepository
    {
        Task<ILookup<int, string>> GetActiveLineNamesByModelMasterIdsAsync(IEnumerable<int> modelMasterIds);
    }
}
