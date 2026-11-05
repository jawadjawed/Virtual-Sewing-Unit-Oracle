// Services/Interfaces/IMachineLineStatusService.cs
using System.Collections.Generic;
using System.Threading.Tasks;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;

namespace Virtual_Sweing_Unit_Web_Based.Services.Interfaces
{
    public interface IMachineLineStatusService
    {
        Task<IEnumerable<LineMachineSummaryDto>> GetLineSummaryAsync();
        //Task<IEnumerable<MachineLineStatusDto>> GetMachineDetailsAsync(string? lineId = null);
        Task<IEnumerable<MachineLineStatusDto>> GetMachineDetailsAsync(string? lineId = null, string? status = null);

    }
}
