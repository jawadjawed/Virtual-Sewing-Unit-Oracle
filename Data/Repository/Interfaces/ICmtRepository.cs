//using CMT_Offline_Testing.Models.DTOs;
//using CMT_Offline_Testing.Models.Entities;

//namespace Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces
//{
//    public interface ICmtRepository
//    {
//        /// <summary>Bundle details shown on the offline screen after a scan.</summary>
//        Task<BundleInfoDto> GetBundleInfoAsync(string bndId);

//        /// <summary>
//        /// Sets STATUS = 'C' and ST_OFFLINE_DATED = SYSDATE on INDUCTION_DTL2.
//        /// cmtId is the CHILD_BARCODE (bundle id). offlineDate/offlineTime are
//        /// ignored, since the database clock is used. Returns false if the bundle
//        /// is not eligible (not inducted, already C/X, or induction not locked).
//        /// </summary>
//        Task<bool> UpdateOfflineStatusAsync(long cmtId, DateTime offlineDate, TimeSpan offlineTime, string empId);

//        Task<CmtTarget> GetByBundleIdAsync(string bndId);
//        Task<CmtTarget> GetByCmtIdAsync(long cmtId);
//    }
//}



using CMT_Offline_Testing.Models.DTOs;
using CMT_Offline_Testing.Models.Entities;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces
{
    public interface ICmtRepository
    {
        Task<CmtTarget> GetByBundleIdAsync(string bndId);
        Task<CmtTarget> GetByCmtIdAsync(long cmtId);
        //Task<CjcBundle> GetBundleAsync(string bndId);
        //Task<CjcDetail> GetBundleDetailsAsync(string cjcNo);
        Task<BundleInfoDto> GetBundleInfoAsync(string bndId);
        Task<bool> UpdateOfflineStatusAsync(long cmtId, string userName);
        //Task<bool> UpdateOfflineStatusAsync(long cmtId, DateTime offlineDate, TimeSpan offlineTime, string empId);

        //Task<List<StitchingDataDto>> GetStitchingDataAsync(string bndId);
        //Task SaveStitchingConfirmationAsync(StitchingConfirmation confirmation);
        // ADD THESE MISSING METHODS
        //Task<List<SalesOrderDto>> GetSalesOrdersAsync(string ihrezE, string bstkd, string vbeln, string soColId, string soSize);
        //Task<List<MprDetailDto>> GetMprDetailsAsync(string vbeln, string posnr, string soMatnr);
        //Task<List<string>> GetProductionOrdersAsync(string vbeln, string posnr, string matnr);
        Task<decimal> GetTotalSamByLineAsync(string lineId);
        //Task<WipOfflineBundleValidationDto?> GetWipOfflineBundleValidationAsync(string bundleId);
        //Task<bool> UpdateWipOfflineStatusAsync(long cmtId, string empId);
    }
}
