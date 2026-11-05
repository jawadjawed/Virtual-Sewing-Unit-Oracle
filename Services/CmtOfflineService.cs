// Services/CmtOfflineService.cs
using CMT_Offline_Testing.Models;
using CMT_Offline_Testing.Models.DTOs;
using CMT_Offline_Testing.Repository.Interfaces;
using CMT_Offline_Testing.Services.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Repositories;


namespace CMT_Offline_Testing.Services
{
    public class CmtOfflineService : ICmtOfflineService
    {
        private readonly ICmtRepository _repository;
        private readonly IStitchingService _stitchingService;
       

        public CmtOfflineService(ICmtRepository repository, IStitchingService stitchingService)
        {
            _repository = repository;
            _stitchingService = stitchingService;
        }

        public async Task<BundleInfoDto> GetBundleInfoAsync(string bndId)
        {
            var info = await _repository.GetBundleInfoAsync(bndId);

            if (info == null)
            {
                return new BundleInfoDto
                {
                    BndId = bndId,
                    StatusMessage = "The bundle is neither inducted nor offline",
                    CanOffline = false
                };
            }

            if (info.Status == "O")
            {
                var inductionTime = info.InductionTime?.ToString(@"hh\:mm\:ss") ?? "";
                info.StatusMessage = $"Inducted But Not Inline FLR {info.FloorId}, Line {info.LineId}, Rng {info.RngId}, " +
                                   $"Ind.Date {info.InductionDate:dd.MM.yyyy}, Ind.Time {inductionTime}, By {info.Usnam}";
                info.CanOffline = true;
            }
            else if (info.Status == "C")
            {
                var inductionTime = info.InductionTime?.ToString(@"hh\:mm\:ss") ?? "";
                var offlineTime = info.OfflineTime?.ToString(@"hh\:mm\:ss") ?? "";
                info.StatusMessage = $"Already Offline FLR {info.FloorId}, Line {info.LineId}, Rng {info.RngId}, " +
                                   $"Ind.Date {info.InductionDate:dd.MM.yyyy}, Ind.Time {inductionTime}, " +
                                   $"Off.Date {info.OfflineDate:dd.MM.yyyy}, Off.Time {offlineTime}";
                info.CanOffline = false;
            }
            else if (info.Status == "X")
            {
                info.StatusMessage = "Cancelled";
                info.CanOffline = false;
            }

            return info;
        }

        public async Task<OperationResult> PerformOfflineAsync(OfflineRequestDto request, string userName)
        {
            // Validate bundle status
            var bundle = await _repository.GetByBundleIdAsync(request.BndId);
            Console.WriteLine();
            if (bundle == null || bundle.Status != "O")
            {
                return OperationResult.Failed("Bundle is not available for offline");
            }

            // Update status to offline
            var success = await _repository.UpdateOfflineStatusAsync(
                bundle.CmtId,
                request.OfflineDate,
                request.OfflineTime,
                userName
            );

            if (!success)
            {
                return OperationResult.Failed("Failed to update offline status");
            }

            // Execute stitching confirmation process (as per ABAP code)
            //await _stitchingService.ExecuteConfirmationAsync(request.BndId);

            return OperationResult.Successful("CMT Offline Successfully");
        }

        public async Task<bool> ValidateBundleForOffline(string bndId)
        {
            var bundle = await _repository.GetByBundleIdAsync(bndId);
            return bundle != null && bundle.Status == "O";
        }
    }
}