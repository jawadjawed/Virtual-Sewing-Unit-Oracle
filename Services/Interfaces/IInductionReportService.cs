using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

namespace Virtual_Sweing_Unit_Web_Based.Services.Interfaces
{
    public interface IInductionReportService
    {
        Task<InductionReportResponse> GetReportAsync(InductionReportFilter filter); 
        Task<InductionFilterOptions> GetFilterOptionsAsync(InductionReportFilter filter);

    }
}
