using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt;

namespace Virtual_Sweing_Unit_Web_Based.Services.Cmt
{
    public class CmtInductionService
    {
        private readonly SapHanaDataAccess _sapData;
        private readonly ILogger<CmtInductionService> _logger;

        public CmtInductionService(SapHanaDataAccess sapData, ILogger<CmtInductionService> logger)
        {
            _sapData = sapData;
            _logger = logger;
        }

        // ===================== CONTROLLER ENTRY =====================
        public async Task<BundleScanResponse> ScanAndInductAsync(BundleScanRequest request, string user)
        {
            user = "TEST";
            if (!await _sapData.ValidatePlantAsync(request.Werks))
                return Error("Invalid Plant ID");

            if (!await _sapData.ValidateFloorAsync(request.Werks, request.FloorId))
                return Error("Invalid Floor ID");

            if (!await _sapData.ValidateLineAsync(request.Werks, request.FloorId, request.LineId))
                return Error("Invalid Line ID");

            if (request.IsRange)
            {
                string rangeId = NormalizeRangeId(request.ScannedValue);
                _logger.LogInformation("Range Scan → Raw: '{Raw}', Final: '{Final}'", request.ScannedValue, rangeId);

                var result = await ProcessRangeInductionAsync(rangeId, request.Werks, request.FloorId, request.LineId, user);
                return ToResponse(result);
            }
            else
            {
                string bndId = NormalizeBundleId(request.ScannedValue);
                _logger.LogInformation("Bundle Scan → Raw: '{Raw}', Final: '{Final}'", request.ScannedValue, bndId);

                var result = await ProcessBundleInductionAsync(bndId, request.Werks, request.FloorId, request.LineId, user, "");
                return ToResponse(result);
            }
        }

        // ===================== BUNDLE PROCESS =====================
        private async Task<InductionResult> ProcessBundleInductionAsync(
            string bndId,
            string werks,
            string floorId,
            string lineId,
            string user,
            string rngId)
        {
            user = "TEST";

            var validation = await _sapData.ValidateBundleAsync(bndId,lineId:lineId);


            if (!validation.Exists) return Fail(validation.ErrorMessage);
            //Cut Paper Validation
            if (!string.IsNullOrEmpty(validation.CutPaperErrorMessage))
                return Fail(validation.CutPaperErrorMessage);

            if (validation.AlreadyInducted)
            {
                var timeStr = $"{validation.ExistingCputm:hh\\:mm\\:ss}";
                var lineName = await _sapData.GetLineNameAsync(werks, validation.ExistingFloorId, validation.ExistingLineId);
                var lineDisplay = string.IsNullOrWhiteSpace(lineName) ? validation.ExistingLineId : lineName;

                var msg = $"Bundle #{bndId} already inducted at Floor {validation.ExistingFloorId}, Line {lineDisplay} on {validation.ExistingCpudt:dd.MM.yyyy} {timeStr}";
                return Fail(msg);
            }

            var cmtId = await _sapData.GetNextCmtIdAsync();

            
            var success = await _sapData.InsertCmtTargetAsync(cmtId, bndId, string.IsNullOrEmpty(rngId) ? "" : rngId, floorId, lineId, user);

            if (!success) return Fail("Bundle Induction Failed");

            var newItem = (await _sapData.GetTargetDataAsync(werks, floorId, lineId))
                            .FirstOrDefault(x => x.CmtId == cmtId);

            return Success("Bundle Induction Successful", newItem);
        }

        // ===================== RANGE PROCESS =====================
        private async Task<InductionResult> ProcessRangeInductionAsync(
            string rngId,
            string werks,
            string floorId,
            string lineId,
            string user)
        {
            user = "TEST";
            var validation = await _sapData.ValidateRangeAsync(rngId,lineId:lineId);

            if (validation.BundleIds.Count == 0) return Fail(validation.ErrorMessage);

            if (validation.AlreadyInducted) return Fail(validation.ErrorMessage);
            //cut paper validation
            if (!string.IsNullOrEmpty(validation.ErrorMessage))
            {
                return Fail(validation.ErrorMessage);
                    
            }
            int successCount = 0, failCount = 0;
            TrgListItem lastItem = null;

            foreach (var bndIdLong in validation.BundleIds)
            {
                // Convert DB long to string with leading zeros
                var bndId = bndIdLong.ToString().PadLeft(10, '0');

                var check = await _sapData.ValidateBundleAsync(bndId, lineId: lineId);
                if (!string.IsNullOrEmpty(check.CutPaperErrorMessage))
                {
                    failCount++;
                    continue;
                }
                if (check.AlreadyInducted)
                {
                    failCount++;
                    continue;
                }

                var cmtId = await _sapData.GetNextCmtIdAsync();
                var success = await _sapData.InsertCmtTargetAsync(cmtId, bndId, rngId, floorId, lineId, user);

                if (success)
                {
                    successCount++;
                    if (bndIdLong == validation.BundleIds.Last())
                    {
                        lastItem = (await _sapData.GetTargetDataAsync(werks, floorId, lineId))
                                    .FirstOrDefault(x => x.CmtId == cmtId);
                    }
                }
                else
                {
                    failCount++;
                }
            }

            if (successCount > 0)
                return Success($"{successCount} Bundle(s) inducted" + (failCount > 0 ? $", {failCount} failed" : ""), lastItem);

            return Fail("All Bundle Inductions Failed");
        }

        // ===================== CONTROLLER SUPPORT =====================
        public async Task<InductionViewModel> GetInductionViewModelAsync(string werks, string floorId, string lineId, string userName)
        {
            userName = "TEST";
            var model = new InductionViewModel
            {
                Werks = werks,
                FloorId = floorId,
                LineId = lineId
            };

            model.FloorList = await _sapData.GetFloorListAsync(werks);

            if (!string.IsNullOrEmpty(floorId))
            {
                model.FloorName = await _sapData.GetFloorNameAsync(werks, floorId);
                model.LineList = await _sapData.GetLineListAsync(werks, floorId);
            }

            if (!string.IsNullOrEmpty(lineId))
            {
                model.LineName = await _sapData.GetLineNameAsync(werks, floorId, lineId);
                model.IsLocked = true;
                model.TargetList = await _sapData.GetTargetDataAsync(werks, floorId, lineId);
            }

            return model;
        }

        public async Task<InductionResult> ProcessInductionAsync(InductionViewModel model, string user)
        {
            user = "TEST";
            if (!await _sapData.ValidatePlantAsync(model.Werks)) return Fail("Invalid Plant ID");
            if (!await _sapData.ValidateFloorAsync(model.Werks, model.FloorId)) return Fail("Invalid Floor ID");
            if (!await _sapData.ValidateLineAsync(model.Werks, model.FloorId, model.LineId)) return Fail("Invalid Line ID");

            if (!string.IsNullOrWhiteSpace(model.BundleId))
            {
                var bndId = NormalizeBundleId(model.BundleId);
                return await ProcessBundleInductionAsync(bndId, model.Werks, model.FloorId, model.LineId, user, "");
            }

            if (!string.IsNullOrEmpty(model.RangeId))
            {
                var rngId = NormalizeRangeId(model.RangeId);
                return await ProcessRangeInductionAsync(rngId, model.Werks, model.FloorId, model.LineId, user);
            }

            return Fail("No Bundle ID or Range ID provided");
        }

        // ===================== NORMALIZATION HELPERS =====================
        private string NormalizeBundleId(string input) => string.IsNullOrWhiteSpace(input) ? "" : input.Trim();
        private string NormalizeRangeId(string input) => string.IsNullOrWhiteSpace(input) ? "" : input.Trim().ToUpper();

        // ===================== RESPONSE HELPERS =====================
        private BundleScanResponse ToResponse(InductionResult result)
        {
            return new BundleScanResponse
            {
                Success = result.Success,
                Message = result.Message,
                MessageType = result.Success ? "success" : "error",
                NewItem = result.NewItem
            };
        }

        private BundleScanResponse Error(string msg) => new() { Success = false, Message = msg, MessageType = "error" };
        private InductionResult Fail(string msg) => new() { Success = false, Message = msg };
        private InductionResult Success(string msg, TrgListItem item = null) => new() { Success = true, Message = msg, NewItem = item };
    }

    public class InductionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public TrgListItem NewItem { get; set; }
    }
}