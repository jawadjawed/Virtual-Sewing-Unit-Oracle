//// Services/IModelService.cs
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation;

//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public interface IModelService
//    {
//        // ---- Existing master model methods (keep them) ----
//        Task<IEnumerable<ModelMasterDto>> GetAllMastersAsync();
//        Task<ModelMasterDto?> GetMasterByIdAsync(int id);
//        Task<ModelMasterDto> CreateMasterAsync(CreateModelMasterDto dto);
//        Task<ModelMasterDto> UpdateMasterAsync(int id, CreateModelMasterDto dto);
//        Task<EfficiencyResponseDto> GetEfficiencyAsync(
//    string date, string werks = null, string floorId = null, string lineId = null);
//        Task DeleteMasterAsync(int id);
//        Task<bool> MasterExistsAsync(int id);
//        Task<bool> MasterCodeExistsAsync(string code);

//        // ---- ⭐ NEW: Clean assignment methods ----
//        Task<IEnumerable<LineAssignmentDto>> GetAllAssignmentsAsync();
//        Task<LineAssignmentDto> AssignModelToLineAsync(AssignModelToLineDto dto);
//        Task<LineAssignmentDto> ChangeLineModelAsync(ChangeLineModelDto dto);
//        Task<LineAssignmentDto> EndAssignmentAsync(int assignmentId, string reason = null);
//        Task<IEnumerable<string>> GetDistinctWerksAsync();
//        Task<IEnumerable<string>> GetDistinctFloorIdsAsync();


//        Task<string?> GetLineIdByNameAsync(string lineName);

//        Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames);

//        Task<AvailableBundleDetailsResponseDto> GetAvailableBundleDetailsAsync(string date, string lineId);
//        Task<OfflineBundleDetailsResponseDto> GetOfflineBundleDetailsAsync(string date, string lineId);
//    }
//}


// Services/IModelService.cs
using DocumentFormat.OpenXml.Drawing.Diagrams;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.ModelOperation;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IModelService
    {
        // ---- Existing master model methods (keep them) ----
        Task<IEnumerable<ModelMasterDto>> GetAllMastersAsync();
        Task<ModelMasterDto?> GetMasterByIdAsync(int id);
        Task<ModelMasterDto> CreateMasterAsync(CreateModelMasterDto dto);
        Task<ModelMasterDto> UpdateMasterAsync(int id, CreateModelMasterDto dto);
        Task<EfficiencyResponseDto> GetEfficiencyAsync(
    string date, string werks = null, string floorId = null, string lineId = null);
        Task DeleteMasterAsync(int id);
        Task<bool> MasterExistsAsync(int id);
        Task<bool> MasterCodeExistsAsync(string code);

        // ---- ⭐ NEW: Clean assignment methods ----
        Task<IEnumerable<LineAssignmentDto>> GetAllAssignmentsAsync();
        Task<LineAssignmentDto> AssignModelToLineAsync(AssignModelToLineDto dto);
        Task<LineAssignmentDto> ChangeLineModelAsync(ChangeLineModelDto dto);
        Task<LineAssignmentDto> EndAssignmentAsync(int assignmentId, string reason = null);
        Task<IEnumerable<string>> GetDistinctWerksAsync();
        Task<IEnumerable<string>> GetDistinctFloorIdsAsync();
        Task<List<StyleDto>> GetStylesAsync();

        Task<string?> GetLineIdByNameAsync(string lineName);

        Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames);

        Task<AvailableBundleDetailsResponseDto> GetAvailableBundleDetailsAsync(string date, string lineId);
        Task<OfflineBundleDetailsResponseDto> GetOfflineBundleDetailsAsync(string date, string lineId);
        Task<InductionInlineBundleDetailsResponseDto> GetInductionInlineDetailsAsync(string date, string lineId);
        Task<List<WipOfflineRaw>> GetWipOfflineEfficiencyAsync(
    string date,
    string werks = null,
    string floorId = null,
    string lineId = null);

        Task<OfflineBundleDetailsResponseDto> GetWipOfflineBundleDetailsAsync(string date, string lineId);

    }
}