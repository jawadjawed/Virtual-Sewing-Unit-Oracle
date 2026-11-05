// Services/LineMonitorService.cs
using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class LineMonitorService : ILineMonitorService
    {
        private readonly ILineMonitorRepository _repository;

        public LineMonitorService(ILineMonitorRepository repository)
        {
            _repository = repository;
        }

        public async Task<LineMonitorResponseDto> GetProductionStatusAsync()
        {
            return await _repository.GetProductionStatusAsync();
        }

        public async Task<List<LineDto>> GetPaginatedLinesAsync(int page, int linesPerPage)
        {
            var allLines = await _repository.GetLinesWithMachinesAsync();

            return allLines
                .Skip(page * linesPerPage)
                .Take(linesPerPage)
                .ToList();
        }

        public async Task<int> GetTotalLinesCountAsync()
        {
            var allLines = await _repository.GetLinesWithMachinesAsync();
            return allLines.Count;
        }
    }
}