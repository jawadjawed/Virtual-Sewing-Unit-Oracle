
using Virtual_Sweing_Unit_Web_Based.Models.DTO;

using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;
using FastReport;
using Microsoft.Extensions.Logging;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.BundleMovement;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class BundleMovementService : IBundleMovementService
    {
        private readonly IBundleMovementRepository _repo;
        private readonly ILogger<BundleMovementService>? _logger;

        public BundleMovementService(
            IBundleMovementRepository repo,
            ILogger<BundleMovementService>? logger = null)
        {
            _repo = repo;
            _logger = logger;
        }

        public Task<IEnumerable<ProcessDTO>> GetProcessesAsync(CancellationToken ct = default) =>
            _repo.GetAllProcessesAsync(ct);

        public async Task<ProcessDTO> GetProcessOrThrowAsync(string processId, CancellationToken ct = default)
        {
            var process = await _repo.GetProcessByIdAsync(processId, ct);
            if (process is null)
                throw new KeyNotFoundException($"Process '{processId}' was not found.");
            return process;
        }

        public Task<IEnumerable<BundleMovementDTO>> GetMovementsAsync(string processId, CancellationToken ct = default) =>
            _repo.GetMovementsByProcessAsync(processId, ct: ct);

        //public async Task<ScanInResultDTO> ScanInAsync(ScanInRequestDTO request, CancellationToken ct = default)
        //{
        //    if (string.IsNullOrWhiteSpace(request.Bndid))
        //        throw new ArgumentException("Bundle barcode is required.");
        //    if (string.IsNullOrWhiteSpace(request.ProcessId))
        //        throw new ArgumentException("Process is required.");
        //    if (request.Tpcs <= 0)
        //        throw new ArgumentException("Total pieces (from barcode) must be greater than zero.");

        //    // A bundle can't be scanned into the same process twice while still open.
        //    var existingOpen = await _repo.GetOpenScanAsync(request.Bndid, request.ProcessId, ct);
        //    if (existingOpen is not null)
        //        throw new InvalidOperationException(
        //            $"Bundle '{request.Bndid}' is already scanned in to this process and awaiting scan-out.");

        //    var bmId = await _repo.ScanInAsync(request, ct);

        //    return new ScanInResultDTO
        //    {
        //        BmId = bmId,
        //        Bndid = request.Bndid,
        //        Tpcs = request.Tpcs,
        //        ProcessId = request.ProcessId,
        //        CpudDt = DateTime.Now
        //    };
        //}
        public async Task<ScanInResultDTO> ScanInAsync(ScanInRequestDTO request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.Bndid))
                throw new ArgumentException("Bundle barcode is required.");
            if (string.IsNullOrWhiteSpace(request.ProcessId))
                throw new ArgumentException("Process is required.");
            if (request.Tpcs <= 0)
                throw new ArgumentException("Total pieces (from barcode) must be greater than zero.");

            // A bundle can't be scanned into ANY process while it's still open
            // (not scanned out) in a different process — it must be scanned out
            // of its current process first.
            var openAnywhere = await _repo.GetOpenScanForBundleAsync(request.Bndid, ct);
            if (openAnywhere is not null && !string.Equals(openAnywhere.ProcessId, request.ProcessId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"Bundle '{request.Bndid}' is still checked in to '{openAnywhere.ProcessName ?? openAnywhere.ProcessId}' and must be scanned out there first.");

            // Same-process duplicate check (unchanged) — a bundle can't be
            // scanned into the same process twice while still open.
            var existingOpen = await _repo.GetOpenScanAsync(request.Bndid, request.ProcessId, ct);
            if (existingOpen is not null)
                throw new InvalidOperationException(
                    $"Bundle '{request.Bndid}' is already scanned in to this process and awaiting scan-out.");

            var bmId = await _repo.ScanInAsync(request, ct);

            return new ScanInResultDTO
            {
                BmId = bmId,
                Bndid = request.Bndid,
                Tpcs = request.Tpcs,
                ProcessId = request.ProcessId,
                CpudDt = DateTime.Now
            };
        }
        public async Task<ScanOutPromptDto> ScanOutCheckAsync(ScanOutCheckRequestDto request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.Bndid))
                throw new ArgumentException("Bundle barcode is required.");
            if (string.IsNullOrWhiteSpace(request.ProcessId))
                throw new ArgumentException("Process is required.");

            var open = await _repo.GetOpenScanAsync(request.Bndid, request.ProcessId, ct);
            if (open is null)
                throw new InvalidOperationException(
                    $"No open scan-in found for bundle '{request.Bndid}' on this process. Scan it in first.");

            // Default actual pieces == tpcs from the barcode/scan-in, exactly as requested.
            return new ScanOutPromptDto
            {
                BmId = open.BmId,
                Bndid = open.Bndid,
                ProcessId = open.ProcessId,
                Tpcs = open.Tpcs,
                ActualPcs = open.Tpcs,
                Remarks = string.Empty
            };
        }

        public async Task ScanOutAsync(ScanOutRequestDto request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.BmId))
                throw new ArgumentException("bm_id is required.");
            if (request.ActualPcs < 0)
                throw new ArgumentException("Actual pieces cannot be negative.");

            var ok = await _repo.ScanOutAsync(request, ct);
            if (!ok)
                throw new InvalidOperationException(
                    "Scan-out failed - the record may already be completed or no longer exists.");
        }

        public async Task<BundleDetailsDTO?> GetBundleDetailsAsync(string bndid, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(bndid))
                throw new ArgumentException("Bundle barcode is required.");


            return await _repo.GetBundleDetailsAsync(bndid, ct);
        }
    }
}