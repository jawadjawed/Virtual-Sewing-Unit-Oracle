using Virtual_Sweing_Unit_Web_Based.Models.DTO.MachineMaster;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class MachineMasterService : IMachineMasterService
    {
        private readonly IMachineMasterRepository _repository;

        public MachineMasterService(IMachineMasterRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<MachineMasterDto>> GetAllMachinesAsync()
        {
            return await _repository.GetAllMachinesAsync();
        }

        public async Task<MachineMasterDto> GetMachineByIdAsync(int machineId)
        {
            return await _repository.GetMachineByIdAsync(machineId);
        }

        public async Task<IEnumerable<MachineMasterDto>> SearchMachinesAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllMachinesAsync();

            return await _repository.SearchMachinesAsync(searchTerm);
        }
    }
}