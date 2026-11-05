using FastReport;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.BundleMovement;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Employee;

namespace Virtual_Sweing_Unit_Web_Based.Services.Interfaces
{
    public interface IBundleMovementService
    {
        Task<BundleDetailsDTO?> GetBundleDetailsAsync(string bndid, CancellationToken ct = default);
        Task<IEnumerable<ProcessDTO>> GetProcessesAsync(CancellationToken ct = default);

        Task<ProcessDTO> GetProcessOrThrowAsync(string processId, CancellationToken ct = default);

        Task<IEnumerable<BundleMovementDTO>> GetMovementsAsync(string processId, CancellationToken ct = default);

        Task<ScanInResultDTO> ScanInAsync(ScanInRequestDTO request, CancellationToken ct = default);

        /// <summary>Looks up the open scan and builds the Edit/Save/Cancel prompt (ActualPcs defaults to Tpcs).</summary>
        Task<ScanOutPromptDto> ScanOutCheckAsync(ScanOutCheckRequestDto request, CancellationToken ct = default);

        Task ScanOutAsync(ScanOutRequestDto request, CancellationToken ct = default);
    }
}
