
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

using Virtual_Sweing_Unit_Web_Based.Models.Dtos;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface ILineService
    {
        Task<IEnumerable<LineDto>> GetAllLinesAsync(string? werks = null, string? floorId = null);
        Task<LineDto?> GetLineByIdAsync(int id);
        Task<IEnumerable<MachineDto>> GetAssignedMachinesAsync(int lineId);
        Task<LineDto> CreateLineAsync(CreateLineDto dto);
        Task UpdateLineAsync(UpdateLineDto dto);
        Task DeleteLineAsync(int id);
        Task<IEnumerable<MachineDto>> GetAvailableMachinesAsync();
        Task AssignMachineAsync(int lineId, int machineId);
        Task RemoveMachineAsync(int lineId, int machineId);
        Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetFilterOptionsAsync();
    }
}