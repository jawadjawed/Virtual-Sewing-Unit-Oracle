//// Repositories/IModelRepository.cs
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
//using Virtual_Sweing_Unit_Web_Based.Models.Entities;

//namespace Virtual_Sweing_Unit_Web_Based.Repositories
//{
//    public interface IModelRepository
//    {
//        // ---- Existing master model methods (keep them) ----
//        Task<IEnumerable<ModelMaster>> GetAllMastersAsync();
//        Task<ModelMaster?> GetMasterByIdAsync(string id);
//        Task<ModelMaster?> GetMasterByCodeAsync(string code);
//        Task<ModelMaster> CreateMasterAsync(ModelMaster master);
//        Task UpdateMasterAsync(ModelMaster master);
//        Task DeleteMasterAsync(string id);
//        Task<bool> MasterExistsAsync(string id);
//        Task<bool> MasterCodeExistsAsync(string code);
//        Task<List<HourlyPiecesRaw>> GetHourlyEfficiencyAsync(
//       string date, string werks = null, string floorId = null, string lineId = null);



//        // ---- ⭐ NEW: Line assignment methods (using zpp_vs_model_asg) ----
//        Task<IEnumerable<LineModelAssignment>> GetAllLineAssignmentsAsync();
//        Task<LineModelAssignment?> GetActiveAssignmentForLineAsync(string lineId);
//        Task<LineModelAssignment?> GetAssignmentByIdAsync(string assignmentId);
//        Task<LineModelAssignment> CreateAssignmentAsync(LineModelAssignment assignment);
//        Task EndAssignmentAsync(string assignmentId, string reason = null);
//        Task<IEnumerable<string>> GetDistinctWerksAsync();
//        Task<IEnumerable<string>> GetDistinctFloorIdsAsync();

//        Task<List<InductionInlineRaw>> GetInductionInlineAsync(
//    string date, string? werks = null, string? floorId = null, string? lineId = null);

//        Task<string?> GetLineIdByNameAsync(string lineName);

//        Task<List<AvailableInductionRaw>> GetAvailableInductionAsync(
//    string date, string? werks = null, string? floorId = null, string? lineId = null);
//        Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames);
//        Task<List<InductionInlineRaw>> GetTodayInlineOfflineAsync(
//    string date, string? werks = null, string? floorId = null, string? lineId = null);
//    }
//}


// Repositories/IModelRepository.cs
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;
using Virtual_Sweing_Unit_Web_Based.Repositories;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repositories
{
    public interface IModelRepository
    {
        // ---- Master model methods ----
        Task<IEnumerable<ModelMaster>> GetAllMastersAsync();
        Task<ModelMaster?> GetMasterByIdAsync(string id);
        Task<ModelMaster?> GetMasterByCodeAsync(string code);
        Task<ModelMaster> CreateMasterAsync(ModelMaster master);
        Task UpdateMasterAsync(ModelMaster master);
        Task DeleteMasterAsync(string id);
        Task<bool> MasterExistsAsync(string id);
        Task<bool> MasterCodeExistsAsync(string code);

        // ---- Efficiency ----
        Task<List<HourlyPiecesRaw>> GetHourlyEfficiencyAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null);

        Task<List<InductionInlineRaw>> GetInductionInlineAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null);

        Task<List<AvailableInductionRaw>> GetAvailableInductionAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null);

        // ---- Line assignment methods ----
        Task<IEnumerable<LineModelAssignment>> GetAllLineAssignmentsAsync();
        Task<LineModelAssignment?> GetActiveAssignmentForLineAsync(string lineId);
        Task<LineModelAssignment?> GetAssignmentByIdAsync(string assignmentId);
        Task<LineModelAssignment> CreateAssignmentAsync(LineModelAssignment assignment);
        Task EndAssignmentAsync(string assignmentId, string reason = null);

        // ---- Filters / lookups ----
        Task<IEnumerable<string>> GetDistinctWerksAsync();
        Task<IEnumerable<string>> GetDistinctFloorIdsAsync();
        Task<string?> GetLineIdByNameAsync(string lineName);
        Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames);
        Task<List<OfflineBundleRaw>> GetOfflineBundleDetailsAsync(string date, string lineId);

        Task<List<AvailableAllDatesRaw>> GetAvailableInductionAllDatesAsync(
    string date, string werks = null, string floorId = null, string lineId = null);
        Task<List<AvailableBundleRaw>> GetAvailableBundleDetailsAsync(string date, string lineId);

        Task<bool> MasterCodeTakenByAnotherAsync(string code, string excludeId);
        Task<List<StyleDto>> GetStylesAsync();

        Task<List<InductionInlineBundleRaw>> GetInductionInlineDetailsAsync(
            string date, string lineId);

        Task<List<OfflineBundleRaw>> GetWipOfflineBundleDetailsAsync(
            string date, string lineId);

        Task<List<WipOfflineRaw>> GetWipOfflineEfficiencyAsync(
            string date, string? werks = null,
            string? floorId = null, string? lineId = null);

        Task<List<HourlyPiecesRaw>> GetHourlyInductedPiecesAsync(
            string date, string? werks = null,
            string? floorId = null, string? lineId = null);
    }
}