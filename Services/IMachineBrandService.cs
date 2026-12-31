using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models;
using static Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine.AvailableMachineDto;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IMachineBrandService
    {
        Task<PagedResult<MachineBrandDto>> GetPagedAsync(MachineBrandFilterDto filter);
        Task<MachineBrandDto?> GetByIdAsync(int id);
        Task<MachineBrandDto> CreateAsync(CreateMachineBrandDto dto, string requestid=null);
        Task<MachineBrandDto> UpdateAsync(UpdateMachineBrandDto dto);
        Task DeleteAsync(int id);
        Task<IEnumerable<Models.DTO.MachineBrandLookupDto>> GetLookupAsync();
    }
}
