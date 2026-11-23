using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.UnitLineMap;

namespace Virtual_Sweing_Unit_Web_Based.Services
{

    public interface IUnitLineMapService
    {
        Task<UnitLineMapResult<IReadOnlyList<UnitLineMapUnitDto>>> GetUnitsAsync();
        Task<UnitLineMapResult<IReadOnlyList<UnitLineMapLineDto>>> GetLinesAsync();
        Task<UnitLineMapResult<IReadOnlyList<UnitLineMapEmployeeDto>>> SearchEmployeesAsync(string? term);
        Task<UnitLineMapResult<string>> SaveUnitAsync(UnitLineMapSaveRequest req);
        Task<UnitLineMapResult<bool>> DeleteUnitAsync(string unitId);
    }

    public class UnitLineMapService : IUnitLineMapService
    {
        private readonly IUnitLineMapRepository _repo;
        private readonly string _werks;

        public UnitLineMapService(IUnitLineMapRepository repo, IConfiguration config)
        {
            _repo = repo;
            _werks = config["Plant:Werks"] ?? "";
        }

        public async Task<UnitLineMapResult<IReadOnlyList<UnitLineMapUnitDto>>> GetUnitsAsync() =>
            UnitLineMapResult<IReadOnlyList<UnitLineMapUnitDto>>.Ok(await _repo.GetUnitsAsync());

        public async Task<UnitLineMapResult<IReadOnlyList<UnitLineMapLineDto>>> GetLinesAsync() =>
            UnitLineMapResult<IReadOnlyList<UnitLineMapLineDto>>.Ok(await _repo.GetLinesAsync(_werks));

        public async Task<UnitLineMapResult<IReadOnlyList<UnitLineMapEmployeeDto>>> SearchEmployeesAsync(string? term)
        {
            term = term?.Trim() ?? "";
            if (term.Length < 2)
                return UnitLineMapResult<IReadOnlyList<UnitLineMapEmployeeDto>>.Ok(Array.Empty<UnitLineMapEmployeeDto>());
            return UnitLineMapResult<IReadOnlyList<UnitLineMapEmployeeDto>>.Ok(
                await _repo.SearchEmployeesAsync(_werks, term, 20));
        }

        public async Task<UnitLineMapResult<string>> SaveUnitAsync(UnitLineMapSaveRequest req)
        {
            req.UnitName = req.UnitName?.Trim() ?? "";
            req.UnitId = req.UnitId?.Trim();
            req.SupervisorId = req.SupervisorId?.Trim() ?? "";
            req.LineIds = (req.LineIds ?? new()).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToList();

            if (req.UnitName.Length == 0) return UnitLineMapResult<string>.Fail("Unit name is required.");
            if (req.UnitName.Length > 10) return UnitLineMapResult<string>.Fail("Unit name can be at most 10 characters.");

            if (await _repo.UnitNameExistsAsync(req.UnitName, req.UnitId))
                return UnitLineMapResult<string>.Fail($"Unit name '{req.UnitName}' already exists.");

            if (req.SupervisorId.Length > 0)
            {
                if (!await _repo.EmployeeExistsAsync(_werks, req.SupervisorId))
                    return UnitLineMapResult<string>.Fail("Selected employee was not found.");

                var other = await _repo.GetUnitIdBySupervisorAsync(req.SupervisorId);
                if (!string.IsNullOrEmpty(other) && other != req.UnitId)
                    return UnitLineMapResult<string>.Fail("This employee is already assigned to another unit.");
            }

            var (unitId, mapped) = await _repo.SaveUnitAsync(req, _werks);
            var skipped = req.LineIds.Count - mapped;

            var msg = skipped > 0
                ? $"Unit saved. {skipped} line(s) were skipped because they belong to another unit."
                : "Unit saved.";
            return UnitLineMapResult<string>.Ok(unitId, msg);
        }

        public async Task<UnitLineMapResult<bool>> DeleteUnitAsync(string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId)) return UnitLineMapResult<bool>.Fail("Unit is required.");
            unitId = unitId.Trim();

            var lineCount = await _repo.GetLineCountAsync(unitId);
            if (lineCount > 0)
                return UnitLineMapResult<bool>.Fail(
                    $"This unit has {lineCount} line(s) mapped. Remove the lines from the unit first, then delete it.");

            await _repo.DeleteUnitAsync(unitId);
            return UnitLineMapResult<bool>.Ok(true, "Unit deleted.");
        }
    }
}
