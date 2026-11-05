// Services/Interfaces/ILineMonitorService.cs
using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;

namespace Virtual_Sweing_Unit_Web_Based.Services.Interfaces
{
    public interface ILineMonitorService
    {
        Task<LineMonitorResponseDto> GetProductionStatusAsync();
        Task<List<LineDto>> GetPaginatedLinesAsync(int page, int linesPerPage);
        Task<int> GetTotalLinesCountAsync();
    }
}