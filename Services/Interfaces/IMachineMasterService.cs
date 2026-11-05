using Virtual_Sweing_Unit_Web_Based.Models.DTO.MachineMaster;

namespace Virtual_Sweing_Unit_Web_Based.Services.Interfaces
{
    public interface IMachineMasterService
    {
        Task<IEnumerable<MachineMasterDto>> GetAllMachinesAsync();
        Task<MachineMasterDto> GetMachineByIdAsync(int machineId);
        Task<IEnumerable<MachineMasterDto>> SearchMachinesAsync(string searchTerm);
    }
}