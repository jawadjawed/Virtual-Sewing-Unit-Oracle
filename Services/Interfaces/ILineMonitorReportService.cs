using Virtual_Sweing_Unit_Web_Based.Models.DTO.LineMonitor;

namespace Virtual_Sweing_Unit_Web_Based.Services.Interfaces
{
    public interface ILineMonitorReportService
    {
        byte[] GeneratePdf(List<LineDto> lines, string filterLineName);
    }
}