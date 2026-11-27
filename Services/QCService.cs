//// Services/QCService.cs
//using Virtual_Sweing_Unit_Web_Based.Data.Repository;
//using Virtual_Sweing_Unit_Web_Based.Data.Sap;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;


//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public class QCService
//    {
//        private readonly QCRepository _repo;
//        private readonly ILogger<QCService> _logger;

//        public QCService(QCRepository repo, ILogger<QCService> logger)
//        {
//            _repo = repo;
//            _logger = logger;
//        }

//        public async Task<BarcodeDetailsDto> ScanBarcodeAsync(string bndId)
//        {
//            var details = await _repo.GetBundleDetailsAsync(bndId);
//            if (details == null) throw new Exception($"Bundle {bndId} not found or not inducted.");
//            return details;
//        }

//        public async Task<InspectionDto> CreateInspectionAsync(string bndId, int actualPcs, string inspectorId)
//        {

//            if (await _repo.InspectionExistsForBundleAsync(bndId))
//                throw new InvalidOperationException($"Bundle {bndId} has already been inspected.");

//            var bundle = await ScanBarcodeAsync(bndId);
//            if (actualPcs <= 0) throw new Exception("Actual piece count must be positive.");

//            var inspId = await _repo.CreateInspectionAsync(bndId, bundle.Tpcs, actualPcs, inspectorId);
//            await _repo.InsertPiecesAsync(inspId, actualPcs);

//            return new InspectionDto
//            {
//                InspId = inspId,
//                BndId = bndId,
//                Tpcs = bundle.Tpcs,
//                ActualPcs = actualPcs,
//                LineId = bundle.LineId,
//                Pieces = await _repo.GetPiecesByInspectionAsync(inspId,bundle.LineId)
//            };
//        }

//        public async Task<List<PieceDto>> GetPiecesAsync(string inspId , string lineId)
//        {
//            return await _repo.GetPiecesByInspectionAsync(inspId,lineId);
//        }

//        public async Task AssignFaultAsync(FaultAssignRequest request)
//        {
//            await _repo.AssignFaultAsync(request.InspieceId, request.FaultId, request.OperationId);
//        }

//        public async Task<List<FaultDto>> GetFaultsAsync() => await _repo.GetFaultsAsync();

//        public async Task<List<OperationDto>> GetOperationsAsync(string lineId) => await _repo.GetOperationsForLineAsync(lineId);

//        public async Task<EmployeeDto> GetEmployeeAsync(string lineId, string operationId) => await _repo.GetEmployeeForOperationAsync(lineId, operationId);
//    }
//}


using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class QCService
    {
        private readonly QCRepository _repo;
        private readonly ILogger<QCService> _logger;

        public QCService(QCRepository repo, ILogger<QCService> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        public async Task<BarcodeDetailsDto> ScanBarcodeAsync(string bndId)
        {
            var details = await _repo.GetBundleDetailsAsync(bndId);
            if (details == null)
                throw new InvalidOperationException($"Bundle {bndId} not found or not inducted.");

            details.InspId = await _repo.GetLatestInspectionIdAsync(bndId);
            if (details.InspId != null)
            {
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

            var inspId = await _repo.CreateInspectionAsync(bndId, bundle.Tpcs, actualPcs, inspectorId);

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

        public Task AssignFaultAsync(FaultAssignRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.InspieceId) ||
                string.IsNullOrWhiteSpace(request.FaultId) ||
                string.IsNullOrWhiteSpace(request.OperationId))
                throw new InvalidOperationException("Piece, fault and operation are required.");

            return _repo.AssignFaultAsync(request.InspieceId, request.FaultId, request.OperationId);
        }

        public Task<List<FaultDto>> GetFaultsAsync() => _repo.GetFaultsAsync();

        public Task<List<OperationDto>> GetOperationsAsync(string lineId) => _repo.GetOperationsForLineAsync(lineId);

        public Task<EmployeeDto> GetEmployeeAsync(string lineId, string operationId) =>
            _repo.GetEmployeeForOperationAsync(lineId, operationId);
    }
}