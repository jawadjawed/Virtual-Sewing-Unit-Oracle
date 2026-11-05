using CMT_Offline_Testing.Models.DTOs;
using CMT_Offline_Testing.Models.Entities;

namespace CMT_Offline_Testing.Repository.Interfaces
{
    public interface ICmtRepository
    {
        Task<CmtTarget> GetByBundleIdAsync(string bndId);
        Task<CmtTarget> GetByCmtIdAsync(long cmtId);
        Task<CjcBundle> GetBundleAsync(string bndId);
        Task<CjcDetail> GetBundleDetailsAsync(string cjcNo);
        Task<BundleInfoDto> GetBundleInfoAsync(string bndId);
        Task<bool> UpdateOfflineStatusAsync(long cmtId, DateTime offlineDate, TimeSpan offlineTime, string userName);
        Task<List<StitchingDataDto>> GetStitchingDataAsync(string bndId);
        Task SaveStitchingConfirmationAsync(StitchingConfirmation confirmation);
        // ADD THESE MISSING METHODS
        Task<List<SalesOrderDto>> GetSalesOrdersAsync(string ihrezE, string bstkd, string vbeln, string soColId, string soSize);
        Task<List<MprDetailDto>> GetMprDetailsAsync(string vbeln, string posnr, string soMatnr);
        Task<List<string>> GetProductionOrdersAsync(string vbeln, string posnr, string matnr);
    }
}
