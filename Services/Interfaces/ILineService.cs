using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Dtos;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface ILineService
    {
        // Lines
        Task<IEnumerable<LineDto>> GetAllLinesAsync(string? werks = null, string? floorId = null, string? search = null);
        Task<LineDto?> GetLineByIdAsync(int id);
        Task<LineDto> CreateLineAsync(CreateLineDto dto);
        Task UpdateLineAsync(UpdateLineDto dto);
        Task DeleteLineAsync(int id);
        Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetFilterOptionsAsync();

        // Machines
        Task<IEnumerable<MachineDto>> GetAvailableMachinesAsync();
        Task<IEnumerable<MachineDto>> GetAssignedMachinesAsync(int lineId);
        Task AssignMachineAsync(int lineId, int machineId);
        Task RemoveMachineAsync(int lineId, int machineId);
    }
}