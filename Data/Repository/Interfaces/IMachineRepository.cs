// Data/Repository/Interfaces/IMachineRepository.cs
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces
{
    public interface IMachineRepository
    {
        Task<IEnumerable<Machine>> GetAllAsync();
        Task<Machine> GetByIdAsync(int id);
        Task<IEnumerable<AvailableMachineDto>> GetAvailableMachinesAsync();
        Task<IEnumerable<Machine>> GetByLineIdAsync(int lineId);
        Task AssignToLineAsync(int machineId, int? lineId);
        Task<bool> ExistsAsync(int id);
        Task<Machine> GetByTagNoAsync(string tagNo);
        Task<bool> ExistsByTagNoNormalizedAsync(string tagNo);
        Task<Machine> GetByTagNoNormalizedAsync(string tagNo);
    }
}