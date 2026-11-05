// Repositories/Interfaces/IMachineLineStatusRepository.cs
using System.Collections.Generic;
using System.Threading.Tasks;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;

namespace Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces
{
    public interface IMachineLineStatusRepository
    {
        //Task<IEnumerable<MachineLineStatusDto>> GetMachineStatusDetailAsync(string? lineId = null);
        Task<IEnumerable<MachineLineStatusDto>> GetMachineStatusDetailAsync(string? lineId = null, string? status = null);
        Task<IEnumerable<LineMachineSummaryDto>> GetLineMachineSummaryAsync();
         }
}
