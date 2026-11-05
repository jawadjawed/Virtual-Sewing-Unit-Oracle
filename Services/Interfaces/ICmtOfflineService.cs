// Services/Interfaces/ICmtOfflineService.cs
using CMT_Offline_Testing.Models;
using CMT_Offline_Testing.Models.DTOs;


namespace CMT_Offline_Testing.Services.Interfaces
{
    public interface ICmtOfflineService
    {
        Task<BundleInfoDto> GetBundleInfoAsync(string bndId);
        Task<OperationResult> PerformOfflineAsync(OfflineRequestDto request, string userName);
        Task<bool> ValidateBundleForOffline(string bndId);
    }
}