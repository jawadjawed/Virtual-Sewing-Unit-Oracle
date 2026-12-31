using Oracle.ManagedDataAccess.Client;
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

        public async Task<BundleScanResponse> ScanAndInductAsync(BundleScanRequest request, string? empId)
        {
            if (string.IsNullOrWhiteSpace(empId))
                return Error("Employee not identified. Please log in again.");

            if (request.IsRange)
                return Error("Range scanning is disabled. Please scan the bundle ID.");

            try
            {
                var selectionError = await _sapData.ValidateSelectionAsync(
                    request.Werks, request.FloorId, request.LineId);
                if (selectionError != null)
                    return Error(selectionError);

                var bndId = NormalizeBundleId(request.ScannedValue);
                _logger.LogInformation("Bundle Scan: '{BndId}', EmpId: {EmpId}", bndId, empId);

                var result = await ProcessBundleInductionAsync(
                    bndId, request.Werks, request.FloorId, request.LineId, empId);
                return ToResponse(result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid input on scan");
                return Error("Invalid employee ID or bundle. Please check and try again.");
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Database error during bundle scan");
                return Error("System busy. Please scan again.");
            }
        }

        private async Task<InductionResult> ProcessBundleInductionAsync(
            string bndId, string werks, string floorId, string lineId, string empId)
        {
            var validation = await _sapData.ValidateBundleAsync(bndId);

            var rejection = RejectionMessage(validation, bndId, lineId);
            if (rejection != null) return Fail(rejection);

            var inducted = await _sapData.InductBundleAsync(bndId, floorId, lineId, empId);

            if (!inducted)
            {
                // Something changed between the check and the update
                var recheck = await _sapData.ValidateBundleAsync(bndId);
                return Fail(RejectionMessage(recheck, bndId, lineId) ?? "Bundle Induction Failed");
            }

            var summary = await _sapData.GetScannedBundlesAsync(werks, floorId, lineId, 1, bndId);
            return Success("Bundle Induction Successful", summary.Items.FirstOrDefault());
        }

        // null = OK to induct
        private static string? RejectionMessage(BundleValidationResult v, string bndId, string lineId)
        {
            if (!v.Exists) return v.ErrorMessage;

            if (v.AlreadyInducted)
            {
                var line = v.ExistingLineName ?? v.ExistingLineId;
                return $"Bundle #{bndId} already inducted at Floor {v.ExistingFloorId}, Line {line} " +
                       $"on {v.ExistingCpudt:dd.MM.yyyy} {v.ExistingCputm:hh\\:mm\\:ss}";
            }

            if (v.AssignedLineId is null)
                return $"Bundle #{bndId} is not assigned to any line. Do Line Wise Induction first.";

            if (v.AssignedLineId != lineId.Trim())
                return $"Bundle #{bndId} belongs to Line {v.AssignedLineName ?? v.AssignedLineId}. " +
                       "It cannot be scanned on this line.";

            return null;
        }

        public async Task<InductionViewModel> GetInductionViewModelAsync(
            string werks, string floorId, string lineId)
        {
            werks = SapHanaDataAccess.Werks;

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

                var summary = await _sapData.GetScannedBundlesAsync(werks, floorId, lineId);
                model.TargetList = summary.Items;
                model.TotalBundles = summary.TotalBundles;
                model.TotalPcs = summary.TotalPcs;
            }

            return model;
        }

        public async Task<InductionResult> ProcessInductionAsync(InductionViewModel model, string? empId)
        {
            if (string.IsNullOrWhiteSpace(empId))
                return Fail("Employee not identified. Please log in again.");

            if (string.IsNullOrWhiteSpace(model.BundleId))
                return Fail("No Bundle ID provided");

            try
            {
                var selectionError = await _sapData.ValidateSelectionAsync(
                    model.Werks, model.FloorId, model.LineId);
                if (selectionError != null) return Fail(selectionError);

                var bndId = NormalizeBundleId(model.BundleId);
                return await ProcessBundleInductionAsync(
                    bndId, model.Werks, model.FloorId, model.LineId, empId);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid input on induction");
                return Fail("Invalid employee ID or bundle. Please check and try again.");
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Database error during induction");
                return Fail("System busy. Please try again.");
            }
        }

        private static string NormalizeBundleId(string input) => input?.Trim() ?? "";

        private static BundleScanResponse ToResponse(InductionResult result) => new()
        {
            Success = result.Success,
            Message = result.Message,
            MessageType = result.Success ? "success" : "error",
            NewItem = result.NewItem
        };

        private static BundleScanResponse Error(string msg) =>
            new() { Success = false, Message = msg, MessageType = "error" };

        private static InductionResult Fail(string msg) =>
            new() { Success = false, Message = msg };

        private static InductionResult Success(string msg, ScannedBundleItem? item = null) =>
            new() { Success = true, Message = msg, NewItem = item };
    }

    public class InductionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public ScannedBundleItem? NewItem { get; set; }
    }
}