// Services/CmtOfflineService.cs
using CMT_Offline_Testing.Models;
using CMT_Offline_Testing.Models.DTOs;
using CMT_Offline_Testing.Services.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Repositories;


namespace CMT_Offline_Testing.Services
{
    public class CmtOfflineService : ICmtOfflineService
    {
        private readonly ICmtRepository _repository;
       

        public CmtOfflineService(ICmtRepository repository )
        {
            _repository = repository;
           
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

        //public async Task<OperationResult> PerformOfflineAsync(OfflineRequestDto request, string userName)
        //{
        //    // Validate bundle status
        //    var bundle = await _repository.GetByBundleIdAsync(request.BndId);
        //    Console.WriteLine();
        //    if (bundle == null || bundle.Status != "O")
        //    {
        //        return OperationResult.Failed("Bundle is not available for offline");
        //    }

        //    // Update status to offline
        //    var success = await _repository.UpdateOfflineStatusAsync(
        //        bundle.CmtId,
        //        request.OfflineDate,
        //        request.OfflineTime,
        //        userName
        //    );

        //    if (!success)
        //    {
        //        return OperationResult.Failed("Failed to update offline status");
        //    }

        //    // Execute stitching confirmation process (as per ABAP code)
        //    //await _stitchingService.ExecuteConfirmationAsync(request.BndId);

        //    return OperationResult.Successful("CMT Offline Successfully");
        //}
        public async Task<OperationResult> PerformOfflineAsync(OfflineRequestDto request, string userName)
        {
            // 1. Get bundle status and CMT ID from CMT_TARGET
            var bundle = await _repository.GetByBundleIdAsync(request.BndId);

            if (bundle == null || bundle.Status != "O")
            {
                return OperationResult.Failed(
                    "Bundle is not available for offline"
                );
            }
            // 2. Get complete bundle information
            var info = await _repository.GetBundleInfoAsync(request.BndId);

            if (info == null)
            {
                return OperationResult.Failed("Bundle information not found");
            }

            // 3. Validate quantity and Line ID
            // Validate bundle quantity
            if (info.Tpcs <= 0 || string.IsNullOrWhiteSpace(bundle.LineId))
            {
                return OperationResult.Failed(
                    $"Invalid bundle quantity or Line ID. Received Pieces: {info.Tpcs}, Line ID: {bundle.LineId}"
                );
            }


            // 4. Validate induction date and time
            if (!info.InductionDate.HasValue || !info.InductionTime.HasValue)
            {
                return OperationResult.Failed(
                    "Bundle induction date/time not available"
                );
            }

            // 5. Get SAM using Line ID from CMT_TARGET
            var totalSam = await _repository.GetTotalSamByLineAsync(bundle.LineId);

            if (totalSam <= 0)
            {
                return OperationResult.Failed("Model operations SAM not configured");
            }

            // 6. Calculate required production time
            decimal requiredMinutes = (info.Tpcs * totalSam) / 2m;

            // 7. Calculate elapsed time
            var inductionDateTime = info.InductionDate.Value.Date
                .Add(info.InductionTime.Value);

            var currentDateTime = DateTime.Now;

            decimal elapsedMinutes = (decimal)(currentDateTime - inductionDateTime).TotalMinutes;

            if (elapsedMinutes < 0)
            {
                return OperationResult.Failed("Invalid bundle induction date/time");
            }

            // 8. Check required production time
            if (elapsedMinutes < requiredMinutes)
            {
                decimal remainingMinutes = requiredMinutes - elapsedMinutes;

                return OperationResult.Failed(
                 $"Offline not allowed. Production time is not yet complete. " +
                 $"Required: {requiredMinutes:F2} minutes, " +
                 $"Elapsed: {elapsedMinutes:F2} minutes, " +
                 $"Remaining: {remainingMinutes:F2} minutes."
             );
            }

            // 9. Update offline status
            var success = await _repository.UpdateOfflineStatusAsync(
                bundle.CmtId,
                //currentDateTime.Date,
                //currentDateTime.TimeOfDay,
                userName
            );

            if (!success)
            {
                return OperationResult.Failed(
                    "Failed to update offline status"
                );
            }

            return OperationResult.Successful(
                "CMT Offline Successfully"
            );
        }


        public async Task<bool> ValidateBundleForOffline(string bndId)
        {
            var bundle = await _repository.GetByBundleIdAsync(bndId);
            return bundle != null && bundle.Status == "O";
        }
    }
}