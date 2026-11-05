using FastReport;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.BundleMovement;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces
{
    public interface IBundleMovementRepository
    {
        Task<BundleDetailsDTO?> GetBundleDetailsAsync(string bndid, CancellationToken ct = default);
        Task<IEnumerable<ProcessDTO>> GetAllProcessesAsync(CancellationToken ct = default);
        Task<BundleMovementDTO?> GetOpenScanForBundleAsync(string bndid, CancellationToken ct = default);
        Task<ProcessDTO?> GetProcessByIdAsync(string processId, CancellationToken ct = default);

        /// <summary>Latest movements for a process, newest first.</summary>
        Task<IEnumerable<BundleMovementDTO>> GetMovementsByProcessAsync(
            string processId, int top = 200, CancellationToken ct = default);

        /// <summary>The open (not-yet-scanned-out) row for a bundle within a process, if any.</summary>
        Task<BundleMovementDTO?> GetOpenScanAsync(
            string bndid, string processId, CancellationToken ct = default);

        Task<string> ScanInAsync(ScanInRequestDTO request, CancellationToken ct = default);

        Task<bool> ScanOutAsync(ScanOutRequestDto request, CancellationToken ct = default);
    }
}
