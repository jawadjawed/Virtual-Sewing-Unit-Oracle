using Sap.Data.Hana;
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

        // ===================== CONTROLLER ENTRY (AJAX scan) =====================
        public async Task<BundleScanResponse> ScanAndInductAsync(BundleScanRequest request, string empId)
        {
            if (string.IsNullOrWhiteSpace(empId))
                return Error("Employee not identified. Please log in again.");

            // Range scanning is switched off: bundle-wise only
            if (request.IsRange)
                return Error("Range scanning is disabled. Please scan the bundle ID.");

            try
            {
                var selectionError = await _sapData.ValidateSelectionAsync(request.Werks, request.FloorId, request.LineId);
                if (selectionError != null)
                    return Error(selectionError);

                string bndId = NormalizeBundleId(request.ScannedValue);
                _logger.LogInformation("Bundle Scan → Raw: '{Raw}', Final: '{Final}', EmpId: {EmpId}",
                    request.ScannedValue, bndId, empId);

                var result = await ProcessBundleInductionAsync(bndId, request.Werks, request.FloorId, request.LineId, empId);
                return ToResponse(result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid employee ID on scan");
                return Error("Invalid employee ID. Please log in again.");
            }
            catch (HanaException ex)
            {
                _logger.LogError(ex, "Database error during bundle scan");
                return Error("System busy. Please scan again.");
            }
        }

        // ===================== BUNDLE PROCESS =====================
        private async Task<InductionResult> ProcessBundleInductionAsync(
            string bndId, string werks, string floorId, string lineId, string empId)
        {
            var validation = await _sapData.ValidateBundleAsync(bndId, lineId);

            if (!validation.Exists) return Fail(validation.ErrorMessage);

            var rejection = RejectionMessage(validation, bndId);
            if (rejection != null) return Fail(rejection);

            // One guarded insert: next CMTID (with retry on collision), not-inducted check,
            // size-wise cut paper check, and the bundle's own RNGID is stored.
            var cmtId = await _sapData.InsertCmtTargetAsync(bndId, validation.RngId ?? "", floorId, lineId, empId);

            if (cmtId == 0)
            {
                // Another scan got there first, or cut paper changed. Re-check to give the real reason.
                var recheck = await _sapData.ValidateBundleAsync(bndId, lineId);
                return Fail(RejectionMessage(recheck, bndId) ?? "Bundle Induction Failed");
            }

            var newItem = (await _sapData.GetTargetDataAsync(werks, floorId, lineId, 1, cmtId)).FirstOrDefault();
            return Success("Bundle Induction Successful", newItem);
        }

        // Turns a validation result into a user message (null = OK to induct)
        private static string RejectionMessage(BundleValidationResult v, string bndId)
        {
            if (!v.Exists) return v.ErrorMessage;

            // "Already inducted" is the more specific message, so it comes first
            if (v.AlreadyInducted)
            {
                var lineDisplay = string.IsNullOrWhiteSpace(v.ExistingLineName) ? v.ExistingLineId : v.ExistingLineName;
                var timeStr = $"{v.ExistingCputm:hh\\:mm\\:ss}";
                return $"Bundle #{bndId} already inducted at Floor {v.ExistingFloorId}, Line {lineDisplay} on {v.ExistingCpudt:dd.MM.yyyy} {timeStr}";
            }

            // Size-wise cut paper rule
            if (!string.IsNullOrEmpty(v.CutPaperErrorMessage))
                return v.CutPaperErrorMessage;

            return null;
        }

        // ===================== CONTROLLER SUPPORT =====================
        public async Task<InductionViewModel> GetInductionViewModelAsync(string werks, string floorId, string lineId)
        {
            var model = new InductionViewModel { Werks = werks, FloorId = floorId, LineId = lineId };

            model.FloorList = await _sapData.GetFloorListAsync(werks);

            if (!string.IsNullOrEmpty(floorId))
            {
                model.LineList = await _sapData.GetLineListAsync(werks, floorId);

                model.FloorName = model.FloorList.FirstOrDefault(f => f.FloorId == floorId)?.FloorName
                                  ?? await _sapData.GetFloorNameAsync(werks, floorId);
            }

            if (!string.IsNullOrEmpty(lineId))
            {
                model.LineName = model.LineList?.FirstOrDefault(l => l.LineId == lineId)?.LineName
                                 ?? await _sapData.GetLineNameAsync(werks, floorId, lineId);
                model.IsLocked = true;
                model.TargetList = await _sapData.GetTargetDataAsync(werks, floorId, lineId);
            }

            return model;
        }

        // Form-post entry (manual bundle entry)
        public async Task<InductionResult> ProcessInductionAsync(InductionViewModel model, string empId)
        {
            if (string.IsNullOrWhiteSpace(empId))
                return Fail("Employee not identified. Please log in again.");

            if (string.IsNullOrWhiteSpace(model.BundleId))
                return Fail("No Bundle ID provided");

            try
            {
                var selectionError = await _sapData.ValidateSelectionAsync(model.Werks, model.FloorId, model.LineId);
                if (selectionError != null) return Fail(selectionError);

                var bndId = NormalizeBundleId(model.BundleId);
                return await ProcessBundleInductionAsync(bndId, model.Werks, model.FloorId, model.LineId, empId);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid employee ID on induction");
                return Fail("Invalid employee ID. Please log in again.");
            }
            catch (HanaException ex)
            {
                _logger.LogError(ex, "Database error during induction");
                return Fail("System busy. Please try again.");
            }
        }

        // ===================== HELPERS =====================
        private static string NormalizeBundleId(string input) => string.IsNullOrWhiteSpace(input) ? "" : input.Trim();

        private static BundleScanResponse ToResponse(InductionResult result) => new BundleScanResponse
        {
            Success = result.Success,
            Message = result.Message,
            MessageType = result.Success ? "success" : "error",
            NewItem = result.NewItem
        };

        private static BundleScanResponse Error(string msg) => new() { Success = false, Message = msg, MessageType = "error" };
        private static InductionResult Fail(string msg) => new() { Success = false, Message = msg };
        private static InductionResult Success(string msg, TrgListItem item = null) => new() { Success = true, Message = msg, NewItem = item };
    }

    public class InductionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public TrgListItem NewItem { get; set; }
    }
}