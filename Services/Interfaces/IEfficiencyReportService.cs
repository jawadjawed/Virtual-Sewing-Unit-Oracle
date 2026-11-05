using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IEfficiencyReportService
    {
        /// <summary>
        /// Till-date efficiency per line and for the floor over [From, To], plus a day / week /
        /// month breakdown. Throws ArgumentException for an invalid range.
        /// </summary>
        Task<EfficiencyReportDto> GetReportAsync(EfficiencyReportQuery query);

        /// <summary>Lines in the plant/floor scope, for the line dropdown.</summary>
        Task<List<LineLookupDto>> GetLinesAsync(string? werks, string? floorId);
    }
}
