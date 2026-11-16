//// Data/Repository/Interfaces/ILineRepository.cs
//using Virtual_Sweing_Unit_Web_Based.Models.Entities;

//namespace Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces
//{
//    public interface ILineRepository
//    {
//        Task<IEnumerable<Line>> GetAllAsync(string? werks = null, string? floorId = null);
//        Task<Line> GetByIdAsync(int id);
//        Task<Line?> GetByIdWithMachinesAsync(int id, string? werks = null, string? floorId = null);
//        Task<Line> CreateAsync(Line line);
//        Task UpdateAsync(Line line);
//        Task DeleteAsync(int id);
//        Task<bool> ExistsAsync(int id);
//        Task<bool> NameExistsAsync(string lineName, int? excludeId = null);
//        Task<int> GetNextLineIdAsync();
//        Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetDistinctPlantsAndFloorsAsync();

//        // ADD THIS METHOD
//        Task<IEnumerable<Machine>> GetAvailableMachinesAsync();
//    }
//}

// Data/Repository/Interfaces/ILineRepository.cs
//using Virtual_Sweing_Unit_Web_Based.Models.Entities;

//namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
//{
//    public interface ILineRepository
//    {
//        Task<IEnumerable<Line>> GetAllWithMachineCountAsync(string? werks = null, string? floorId = null);
//        Task<Line?> GetByIdAsync(int id);
//        Task<Line?> GetByIdWithMachinesAsync(int id);
//        Task<bool> ExistsAsync(int id);
//        Task<bool> NameExistsAsync(string lineName, int? excludeId = null);
//        Task<Line> CreateAsync(Line line);
//        Task UpdateAsync(Line line);
//        Task DeleteAsync(int id);
//        Task<IEnumerable<Machine>> GetAvailableMachinesAsync();
//        Task<IEnumerable<Machine>> GetMachinesAssignedToLineAsync(int lineId);
//        Task AssignMachineToLineAsync(int lineId, int machineId);
//        Task RemoveMachineFromLineAsync(int lineId, int machineId);
//        Task<int> GetNextLineIdAsync();
//        Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetDistinctPlantsAndFloorsAsync();
//    }
//}


using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public interface ILineRepository
    {
        Task<IEnumerable<Line>> GetAllWithMachineCountAsync(string? werks = null, string? floorId = null);
        Task<Line?> GetByIdAsync(int id);
        Task<Line?> GetByIdWithMachinesAsync(int id);
        Task<bool> ExistsAsync(int id);
        Task<bool> NameExistsAsync(string lineName, int? excludeId = null);
        Task<Line> CreateAsync(Line line);
        Task UpdateAsync(Line line);
        Task DeleteAsync(int id);
        Task<IEnumerable<Machine>> GetAvailableMachinesAsync();
        Task<IEnumerable<Machine>> GetMachinesAssignedToLineAsync(int lineId);
        Task AssignMachineToLineAsync(int lineId, int machineId);
        Task RemoveMachineFromLineAsync(int lineId, int machineId);
        Task<int> GetNextLineIdAsync();
        Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetDistinctPlantsAndFloorsAsync();


        Task<IReadOnlyList<MachineUsageDto>> GetActiveMachineUsageAsync(int machineId);
        Task<IReadOnlyList<MachineUsageDto>> GetActiveUsageForLineAsync(int lineId);
    }
}
