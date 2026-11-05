using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;

namespace Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces
{
    public interface ILineMonitorRepository
    {
        Task<LineMonitorResponseDto> GetProductionStatusAsync();
        Task<List<LineDto>> GetLinesWithMachinesAsync();
    }
}