

using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class QCService(QCRepository repo, ILogger<QCService> logger,IClientInfoProvider client )
    {
        private readonly QCRepository _repo = repo;
        private readonly ILogger<QCService> _logger = logger;
        private readonly IClientInfoProvider _client=client;
        public async Task<BarcodeDetailsDto> ScanBarcodeAsync(string bndId)
        {
            var details = await _repo.GetBundleDetailsAsync(bndId) ?? throw new InvalidOperationException($"Bundle {bndId} not found or not inducted.");
            details.InspId = await _repo.GetLatestInspectionIdAsync(bndId);
            if (details.InspId != null)
            {
                details.RejectedPcs = await _repo.GetRejectedPieceCountAsync(details.InspId);
                details.InspectedPcs = await _repo.GetPieceCountAsync(details.InspId);
                details.DefectivePcs = await _repo.GetDefectivePieceCountAsync(details.InspId);
            }

            return details;
        }

        public async Task<InspectionDto> CreateInspectionAsync(string bndId, int actualPcs, string inspectorId)
        {
            var bundle = await ScanBarcodeAsync(bndId);

            if (actualPcs <= 0)
                throw new InvalidOperationException("Actual piece count must be positive.");
            if (actualPcs > bundle.Tpcs)
                throw new InvalidOperationException($"Actual pieces cannot exceed {bundle.Tpcs}.");

            var inspId = await _repo.CreateInspectionAsync(bndId, bundle.Tpcs, actualPcs, inspectorId,
     _client.GetEmployeeId(), _client.GetIpAddress());

            return new InspectionDto
            {
                InspId = inspId,
                BndId = bndId,
                Tpcs = bundle.Tpcs,
                ActualPcs = actualPcs,
                LineId = bundle.LineId,
                Pieces = await _repo.GetPiecesByInspectionAsync(inspId, bundle.LineId)
            };
        }

        public async Task<AddPiecesResultDto> AddPiecesAsync(string bndId, int count)
        {
            var bundle = await ScanBarcodeAsync(bndId);

            if (bundle.InspId == null)
                throw new InvalidOperationException("This bundle has no inspection yet.");
            if (count <= 0)
                throw new InvalidOperationException("Additional pieces must be positive.");

            return await _repo.AddPiecesAsync(bundle.InspId, count, bundle.Tpcs);
        }

        public Task<List<PieceDto>> GetPiecesAsync(string inspId, string lineId) =>
            _repo.GetPiecesByInspectionAsync(inspId, lineId);

        public Task<int> CompleteInspectionAsync(CompleteInspectionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.InspId))
                throw new InvalidOperationException("Inspection ID is required.");

            if (request.Faults.Any(f => string.IsNullOrWhiteSpace(f.InspieceId) ||
                    string.IsNullOrWhiteSpace(f.FaultId) || string.IsNullOrWhiteSpace(f.OperationId)))
                throw new InvalidOperationException("Piece, fault and operation are required.");

            if (request.RejectedPieceIds.Any(id => request.Faults.All(f => f.InspieceId != id)))
                throw new InvalidOperationException("Every rejected piece needs a fault and operation.");

            return _repo.CompleteInspectionAsync(request);
        }

        public Task<List<FaultDto>> GetFaultsAsync() => _repo.GetFaultsAsync();

        public Task<List<OperationDto>> GetOperationsAsync(string lineId) => _repo.GetOperationsForLineAsync(lineId);

        public Task<EmployeeDto> GetEmployeeAsync(string lineId, string operationId)
        {
            return _repo.GetEmployeeForOperationAsync(lineId, operationId);
        }
    }
}