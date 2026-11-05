using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IMachineTypeService
    {
        Task<PagedResult<MachineTypeDto>> GetPagedAsync(MachineTypeFilterDto filter);
        Task<MachineTypeDto?> GetByIdAsync(int id);
        Task<MachineTypeDto> CreateAsync(CreateMachineTypeDto dto);
        Task<MachineTypeDto> UpdateAsync(UpdateMachineTypeDto dto);
        Task DeleteAsync(int id);
        Task<IEnumerable<MachineTypeLookupDto>> GetLookupAsync();
    }
}
