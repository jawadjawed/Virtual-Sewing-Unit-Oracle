
//using System.Text.RegularExpressions;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
//using Virtual_Sweing_Unit_Web_Based.Models.Entities;
//using Virtual_Sweing_Unit_Web_Based.Data.Repository;
//using Virtual_Sweing_Unit_Web_Based.Helpers;
//using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public class ModelService : IModelService
//    {
//        private const int FirstHour = 9;
//        private const int LastHour = 17;
//        private const int BreakHour = 13;
//        private const int WorkingHours = 8;

//        private readonly IModelRepository _repo;
//        private readonly ILogger<ModelService> _logger;

//        public ModelService(IModelRepository repo, ILogger<ModelService> logger)
//        {
//            _repo = repo;
//            _logger = logger;
//        }


//        private static string ToSapId(int id) => id.ToString();

//        public async Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames) =>
//            await _repo.GetLineIdsByNamesAsync(lineNames);

//        public async Task<string?> GetLineIdByNameAsync(string lineName) =>
//            await _repo.GetLineIdByNameAsync(lineName);

//        public async Task<AvailableBundleDetailsResponseDto> GetAvailableBundleDetailsAsync(string date, string lineId)
//        {
//            var rows = await _repo.GetAvailableBundleDetailsAsync(date, lineId);

//            var bundles = rows.Select(r => new AvailableBundleDetailDto
//            {
//                BundleId = r.BundleId?.Trim() ?? "",
//                RangeNo = r.RangeNo?.Trim() ?? "",
//                JobCard = r.JobCard?.Trim() ?? "",
//                WorkOrder = r.WorkOrder ?? "",
//                CustomerName = r.CustomerName ?? "",
//                PoNo = r.PoNo ?? "",
//                Style = r.Style ?? "",
//                FabricColor = r.FabricColor ?? "",
//                Size = r.Size ?? "",
//                Pieces = r.Pieces,
//                ReceivedOn = ParseDecimalTimestamp(r.ReceivedRaw)
//            })
//             .GroupBy(b => b.BundleId)
//    .Select(g => g.First())
//    .OrderBy(b => b.RangeNo, NaturalStringComparer.Instance)
//    .ThenBy(b => b.Size, SizeComparer.Instance)
//    .ThenBy(b => b.BundleId, NaturalStringComparer.Instance)
//    .ToList();

//            return new AvailableBundleDetailsResponseDto
//            {
//                TotalBundles = bundles.Count,
//                TotalPieces = bundles.Sum(b => b.Pieces),
//                Bundles = bundles
//            };
//        }

//        private static DateTime? ParseDecimalTimestamp(decimal value)
//        {
//            if (value <= 0) return null;
//            var s = decimal.Truncate(value).ToString("0").PadLeft(14, '0');
//            return DateTime.TryParseExact(s, "yyyyMMddHHmmss",
//                System.Globalization.CultureInfo.InvariantCulture,
//                System.Globalization.DateTimeStyles.None, out var dt) ? dt : null;
//        }


//        public async Task<IEnumerable<ModelMasterDto>> GetAllMastersAsync()
//        {
//            var masters = await _repo.GetAllMastersAsync();
//            return masters.Select(m => new ModelMasterDto
//            {
//                ModelMasterId = int.TryParse(m.ModelMasterId, out var i) ? i : 0,
//                ModelCode = m.ModelCode,
//                ModelName = m.ModelName,
//                ModelDescription = m.ModelDescription,
//                Category = m.Category,
//                Target = m.Target,
//                IsActive = m.IsActive == "1",
//                UsageCount = 0
//            });
//        }

//        public async Task<ModelMasterDto?> GetMasterByIdAsync(int id)
//        {
//            var master = await _repo.GetMasterByIdAsync(ToSapId(id));
//            if (master == null) return null;
//            return new ModelMasterDto
//            {
//                ModelMasterId = int.TryParse(master.ModelMasterId, out var i) ? i : 0,
//                ModelCode = master.ModelCode,
//                ModelName = master.ModelName,
//                ModelDescription = master.ModelDescription,
//                Category = master.Category,
//                Target = master.Target,
//                IsActive = master.IsActive == "1"
//            };
//        }

//        public async Task<OfflineBundleDetailsResponseDto> GetOfflineBundleDetailsAsync(string date, string lineId)
//        {
//            var rows = await _repo.GetOfflineBundleDetailsAsync(date, lineId);

//            var bundles = rows.Select(r => new OfflineBundleDetailDto
//            {
//                BundleId = r.BundleId?.Trim() ?? "",
//                RangeNo = r.RangeNo?.Trim() ?? "",
//                JobCard = r.JobCard?.Trim() ?? "",
//                WorkOrder = r.WorkOrder ?? "",
//                CustomerName = r.CustomerName ?? "",
//                PoNo = r.PoNo ?? "",
//                Style = r.Style ?? "",
//                FabricColor = r.FabricColor ?? "",
//                Size = r.Size ?? "",
//                Pieces = r.Pieces,
//                InductionInline = ParseSapDateTime(r.InlineDate, r.InlineTime),
//                InductionOffline = ParseSapDateTime(r.OfflineDate, r.OfflineTime)
//            }).OrderBy(b => b.RangeNo, NaturalStringComparer.Instance)
//.ThenBy(b => b.Size, SizeComparer.Instance)
//.ThenBy(b => b.BundleId, NaturalStringComparer.Instance)
//.ToList();

//            return new OfflineBundleDetailsResponseDto
//            {
//                TotalBundles = bundles.Count,
//                TotalPieces = bundles.Sum(b => b.Pieces),
//                Bundles = bundles
//            };
//        }


//        private static DateTime? ParseSapDateTime(string? date, string? time)
//        {
//            date = date?.Trim();
//            time = time?.Trim();
//            if (string.IsNullOrEmpty(date) || date == "0" || date == "00000000") return null;

//            time = string.IsNullOrEmpty(time) || time == "0" ? "000000" : time.PadLeft(6, '0');

//            return DateTime.TryParseExact(date + time, "yyyyMMddHHmmss",
//                System.Globalization.CultureInfo.InvariantCulture,
//                System.Globalization.DateTimeStyles.None, out var dt)
//                ? dt
//                : null;
//        }
//        private static int ToDisplayHour(int rawHour)
//        {
//            if (rawHour < FirstHour) return FirstHour;        // 8-9 (and earlier) -> 9-10
//            if (rawHour > LastHour) return LastHour;          // 18:00+ -> 17-18
//            if (rawHour == BreakHour) return BreakHour + 1;   // scanned during break -> 14-15
//            return rawHour;
//        }

//        //public async Task<ModelMasterDto> CreateMasterAsync(CreateModelMasterDto dto)
//        //{
//        //    var existing = await _repo.GetMasterByCodeAsync(dto.ModelCode);
//        //    if (existing != null)
//        //        throw new InvalidOperationException($"Model code '{dto.ModelCode}' already exists");

//        //    var master = new ModelMaster
//        //    {
//        //        ModelCode = dto.ModelCode.ToUpper().Trim(),
//        //        ModelName = dto.ModelName,
//        //        ModelDescription = dto.ModelDescription,
//        //        Category = dto.Category,
//        //        Target = dto.Target
//        //    };

//        //    var created = await _repo.CreateMasterAsync(master);
//        //    _logger.LogInformation("Created master model {ModelCode} with ID {Id}",
//        //        created.ModelCode, created.ModelMasterId);

//        //    return new ModelMasterDto
//        //    {
//        //        ModelMasterId = int.TryParse(created.ModelMasterId, out var i) ? i : 0,
//        //        ModelCode = created.ModelCode,
//        //        ModelName = created.ModelName,
//        //        ModelDescription = created.ModelDescription,
//        //        Category = created.Category,
//        //        Target = created.Target,
//        //        IsActive = created.IsActive == "1"
//        //    };
//        //}
//        public async Task<ModelMasterDto> CreateMasterAsync(CreateModelMasterDto dto)
//        {
//            var code = NormalizeCode(dto.ModelCode);
//            ValidateMasterInput(code, dto.ModelName);

//            if (await _repo.MasterCodeExistsAsync(code))
//                throw new InvalidOperationException($"Module code '{code}' already exists");

//            var master = new ModelMaster
//            {
//                ModelCode = code,
//                ModelName = dto.ModelName.Trim(),
//                ModelDescription = dto.ModelDescription,
//                Category = dto.Category,
//                Target = dto.Target
//            };

//            var created = await _repo.CreateMasterAsync(master);
//            _logger.LogInformation("Created master model {ModelCode} with ID {Id}",
//                created.ModelCode, created.ModelMasterId);

//            return new ModelMasterDto
//            {
//                ModelMasterId = int.TryParse(created.ModelMasterId, out var i) ? i : 0,
//                ModelCode = created.ModelCode,
//                ModelName = created.ModelName,
//                ModelDescription = created.ModelDescription,
//                Category = created.Category,
//                Target = created.Target,
//                IsActive = created.IsActive == "1"
//            };
//        }

//        public async Task<IEnumerable<string>> GetDistinctWerksAsync() =>
//            await _repo.GetDistinctWerksAsync();

//        public async Task<IEnumerable<string>> GetDistinctFloorIdsAsync() =>
//            await _repo.GetDistinctFloorIdsAsync();

//        //public async Task<ModelMasterDto> UpdateMasterAsync(int id, CreateModelMasterDto dto)
//        //{
//        //    var master = await _repo.GetMasterByIdAsync(ToSapId(id));
//        //    if (master == null) throw new KeyNotFoundException($"Master model {id} not found");

//        //    if (!string.Equals(master.ModelCode, dto.ModelCode, StringComparison.OrdinalIgnoreCase))
//        //    {
//        //        var existing = await _repo.GetMasterByCodeAsync(dto.ModelCode);
//        //        if (existing != null)
//        //            throw new InvalidOperationException($"Model code '{dto.ModelCode}' already exists");
//        //    }

//        //    master.ModelCode = dto.ModelCode.ToUpper().Trim();
//        //    master.ModelName = dto.ModelName;
//        //    master.ModelDescription = dto.ModelDescription;
//        //    master.Category = dto.Category;
//        //    master.Target = dto.Target;

//        //    await _repo.UpdateMasterAsync(master);

//        //    return new ModelMasterDto
//        //    {
//        //        ModelMasterId = int.TryParse(master.ModelMasterId, out var i) ? i : 0,
//        //        ModelCode = master.ModelCode,
//        //        ModelName = master.ModelName,
//        //        ModelDescription = master.ModelDescription,
//        //        Category = master.Category,
//        //        Target = master.Target,
//        //        IsActive = master.IsActive == "1"
//        //    };
//        //}

//        private static string NormalizeCode(string? code) => (code ?? "").Trim().ToUpperInvariant();

//        private static void ValidateMasterInput(string code, string? name)
//        {
//            if (string.IsNullOrWhiteSpace(code))
//                throw new InvalidOperationException("Module Code is required");
//            if (string.IsNullOrWhiteSpace(name))
//                throw new InvalidOperationException("Module Name is required");
//        }
//        public async Task<ModelMasterDto> UpdateMasterAsync(int id, CreateModelMasterDto dto)
//        {
//            var sapId = ToSapId(id);
//            var master = await _repo.GetMasterByIdAsync(sapId);
//            if (master == null) throw new KeyNotFoundException($"Master model {id} not found");

//            var newCode = NormalizeCode(dto.ModelCode);
//            ValidateMasterInput(newCode, dto.ModelName);

//            // Only block if ANOTHER active record already uses this code
//            if (await _repo.MasterCodeTakenByAnotherAsync(newCode, sapId))
//                throw new InvalidOperationException($"Module code '{newCode}' already exists");

//            var oldCode = master.ModelCode;
//            master.ModelCode = newCode;
//            master.ModelName = dto.ModelName.Trim();
//            master.ModelDescription = dto.ModelDescription;
//            master.Category = dto.Category;
//            master.Target = dto.Target;

//            await _repo.UpdateMasterAsync(master);

//            if (!string.Equals(oldCode?.Trim(), newCode, StringComparison.OrdinalIgnoreCase))
//                _logger.LogInformation("Master model {Id} code changed {Old} -> {New}", id, oldCode, newCode);

//            return new ModelMasterDto
//            {
//                ModelMasterId = int.TryParse(master.ModelMasterId, out var i) ? i : 0,
//                ModelCode = master.ModelCode,
//                ModelName = master.ModelName,
//                ModelDescription = master.ModelDescription,
//                Category = master.Category,
//                Target = master.Target,
//                IsActive = master.IsActive == "1"
//            };
//        }
//        public async Task DeleteMasterAsync(int id)
//        {
//            await _repo.DeleteMasterAsync(ToSapId(id));
//        }

//        public async Task<IEnumerable<LineAssignmentDto>> GetAllAssignmentsAsync()
//        {
//            var rows = await _repo.GetAllLineAssignmentsAsync();
//            return rows.Select(MapToDto).ToList();
//        }

//        public async Task<LineAssignmentDto> AssignModelToLineAsync(AssignModelToLineDto dto)
//        {
//            var entity = new LineModelAssignment
//            {
//                LineId = dto.LineId.ToString(),
//                ModelMasterId = dto.ModelMasterId.ToString()
//            };

//            var created = await _repo.CreateAssignmentAsync(entity);
//            return await GetAssignmentDtoAsync(created.AssignmentId);
//        }

//        public async Task<LineAssignmentDto> ChangeLineModelAsync(ChangeLineModelDto dto)
//        {
//            var active = await _repo.GetActiveAssignmentForLineAsync(dto.LineId.ToString());
//            if (active != null)
//                await _repo.EndAssignmentAsync(active.AssignmentId, "Model Changed");

//            return await AssignModelToLineAsync(new AssignModelToLineDto
//            {
//                ModelMasterId = dto.NewModelMasterId,
//                LineId = dto.LineId
//            });
//        }

//        public async Task<LineAssignmentDto> EndAssignmentAsync(int assignmentId, string reason = null)
//        {
//            await _repo.EndAssignmentAsync(assignmentId.ToString(), reason);
//            return await GetAssignmentDtoAsync(assignmentId.ToString());
//        }


//        public async Task<bool> MasterExistsAsync(int id) =>
//            await _repo.MasterExistsAsync(ToSapId(id));

//        public async Task<bool> MasterCodeExistsAsync(string code) =>
//            await _repo.MasterCodeExistsAsync(code);

//        private static LineAssignmentDto MapToDto(LineModelAssignment a)
//        {
//            return new LineAssignmentDto
//            {
//                AssignmentId = int.TryParse(a.AssignmentId, out var aid) ? aid : 0,
//                LineId = int.TryParse(a.LineId, out var lid) ? lid : 0,
//                LineName = a.LineName ?? "",
//                ModelMasterId = int.TryParse(a.ModelMasterId, out var mid) ? mid : 0,
//                ModelCode = a.ModelCode ?? "",
//                ModelName = a.ModelName ?? "",
//                IsActive = a.IsActive == "1",
//                EndReason = a.EndReason
//            };
//        }

//        private async Task<LineAssignmentDto> GetAssignmentDtoAsync(string assignmentId)
//        {
//            var row = await _repo.GetAssignmentByIdAsync(assignmentId);
//            if (row == null) throw new KeyNotFoundException($"Assignment {assignmentId} not found");
//            return MapToDto(row);
//        }

//        public async Task<EfficiencyResponseDto> GetEfficiencyAsync(
//            string date, string? werks = null, string? floorId = null, string? lineId = null)
//        {
//            var rawData = await _repo.GetHourlyEfficiencyAsync(date, werks, floorId, lineId);

//            if (rawData == null || !rawData.Any())
//            {
//                return new EfficiencyResponseDto
//                {
//                    OverallEfficiency = 0,
//                    Lines = new List<EfficiencyLineDto>()
//                };
//            }

//            // Induction-inline totals for the same filters/date
//            var inductionData = await _repo.GetInductionInlineAsync(date, werks, floorId, lineId);
//            var inductionByLine = inductionData.ToDictionary(x => x.LineId, x => x.Pieces);

//            // Cut paper totals (paper count, total pieces, available pieces)
//            var cutData = await _repo.GetAvailableInductionAsync(date, werks, floorId, lineId);
//            var cutByLine = cutData.ToDictionary(x => x.LineId);

//            var lines = new List<EfficiencyLineDto>();

//            foreach (var g in rawData.GroupBy(r => r.LineId))
//            {
//                var first = g.First();

//                // cut is null when the line has no cut papers for this date
//                cutByLine.TryGetValue(first.LineId, out var cut);
//                var modelNames = (first.ModelName ?? "")
//                    .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
//                    .ToList();

//                var line = new EfficiencyLineDto
//                {
//                    LineId = int.TryParse(first.LineId, out var lid) ? lid : 0,
//                    LineName = first.LineName,
//                    ModelName = modelNames.Count > 0 ? string.Join(", ", modelNames) : "No Model",
//                    ModelNames = modelNames,
//                    Target = first.Target,
//                    TotalInductionInline = inductionByLine.TryGetValue(first.LineId, out var induced)
//                        ? induced
//                        : 0,
//                    AvailableInduction = cut?.AvailablePieces ?? 0,
//                    CutPapers = cut?.CutPapers ?? 0,
//                    TotalCutPaperPieces = cut?.TotalPieces ?? 0,
//                    BalOffline = cut?.BalOfflinePieces ?? 0
//                };

//                // Apply the time rules: merge raw hours into display slots
//                var piecesBySlot = g
//                    .GroupBy(r => ToDisplayHour(r.Hour))
//                    .ToDictionary(x => x.Key, x => x.Sum(r => r.Pieces));

//                decimal hourlyTarget = line.Target > 0 ? line.Target / WorkingHours : 0m;
//                decimal totalPieces = 0;

//                for (int h = FirstHour; h <= LastHour; h++)
//                {
//                    if (h == BreakHour) continue;   // no data for the break slot

//                    piecesBySlot.TryGetValue(h, out var pcs);
//                    totalPieces += pcs;

//                    line.Hours.Add(new HourlyEfficiencyDto
//                    {
//                        Hour = h,
//                        Pieces = pcs,
//                        Efficiency = hourlyTarget > 0
//                            ? Math.Round(pcs / hourlyTarget * 100m, 1)
//                            : 0m
//                    });
//                }

//                line.DailyEfficiency = line.Target > 0
//                    ? Math.Round(totalPieces / line.Target * 100m, 1)
//                    : 0m;
//                line.TotalOfflinePieces = totalPieces;
//                // Inline + Offline for today's cut papers (Cut Paper Pcs = Available + this)
//                line.TotalInlineOffline = cut?.ScannedPieces ?? 0;

//                lines.Add(line);
//            }

//            // Natural order: 1, 2, 3 ... 10, 11, 12
//            lines = lines
//                .OrderBy(l => l.LineName, NaturalStringComparer.Instance)
//                .ThenBy(l => l.LineId)
//                .ToList();

//            var overallPieces = lines.Sum(l => l.Hours.Sum(h => h.Pieces));
//            var overallTarget = lines.Sum(l => l.Target);

//            return new EfficiencyResponseDto
//            {
//                OverallEfficiency = overallTarget > 0
//                    ? Math.Round((overallPieces / overallTarget) * 100m, 1)
//                    : 0,
//                Lines = lines
//            };
//        }

//    }
//}



using DocumentFormat.OpenXml.Drawing.Diagrams;
using System.Globalization;
using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;
using Virtual_Sweing_Unit_Web_Based.Repositories;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public class ModelService : IModelService
    {
        private const int FirstHour = 9;
        private const int LastHour = 17;
        private const int BreakHour = 13;
        private const int WorkingHours = 8;

        private readonly IModelRepository _repo;
        private readonly ILogger<ModelService> _logger;

        public ModelService(IModelRepository repo, ILogger<ModelService> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        // ------------------------------------------------------------------
        // Lines and filters
        // ------------------------------------------------------------------
        public async Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames) =>
            await _repo.GetLineIdsByNamesAsync(lineNames);

        public async Task<string?> GetLineIdByNameAsync(string lineName) =>
            await _repo.GetLineIdByNameAsync(lineName);

        public async Task<IEnumerable<string>> GetDistinctWerksAsync() =>
            await _repo.GetDistinctWerksAsync();

        public async Task<IEnumerable<string>> GetDistinctFloorIdsAsync() =>
            await _repo.GetDistinctFloorIdsAsync();

        // ------------------------------------------------------------------
        // Styles
        // ------------------------------------------------------------------
        public async Task<List<StyleDto>> GetStylesAsync() =>
            await _repo.GetStylesAsync();

        // ------------------------------------------------------------------
        // Model master
        // ------------------------------------------------------------------
        public async Task<IEnumerable<ModelMasterDto>> GetAllMastersAsync()
        {
            var masters = await _repo.GetAllMastersAsync();
            return masters.Select(ToMasterDto).ToList();
        }

        public async Task<ModelMasterDto?> GetMasterByIdAsync(int id)
        {
            var master = await _repo.GetMasterByIdAsync(ToSapId(id));
            return master == null ? null : ToMasterDto(master);
        }

        public async Task<ModelMasterDto> CreateMasterAsync(CreateModelMasterDto dto)
        {
            var code = NormalizeCode(dto.ModelCode);
            ValidateMasterInput(code, dto.ModelName);

            if (await _repo.MasterCodeExistsAsync(code))
                throw new InvalidOperationException($"Module code '{code}' already exists");

            var created = await _repo.CreateMasterAsync(new ModelMaster
            {
                ModelCode = code,
                ModelName = dto.ModelName.Trim(),
                ModelDescription = NormalizeStyle(dto.ModelDescription), // style code
                Category = dto.Category,
                Target = dto.Target
            });

            _logger.LogInformation("Created master model {ModelCode} with ID {Id}",
                created.ModelCode, created.ModelMasterId);

            return ToMasterDto(created);
        }

        public async Task<ModelMasterDto> UpdateMasterAsync(int id, CreateModelMasterDto dto)
        {
            var sapId = ToSapId(id);
            var master = await _repo.GetMasterByIdAsync(sapId)
                ?? throw new KeyNotFoundException($"Master model {id} not found");

            var newCode = NormalizeCode(dto.ModelCode);
            ValidateMasterInput(newCode, dto.ModelName);

            // Only block if ANOTHER active record already uses this code
            if (await _repo.MasterCodeTakenByAnotherAsync(newCode, sapId))
                throw new InvalidOperationException($"Module code '{newCode}' already exists");

            var oldCode = master.ModelCode;
            master.ModelCode = newCode;
            master.ModelName = dto.ModelName.Trim();
            master.ModelDescription = NormalizeStyle(dto.ModelDescription); // fills NULL or overwrites
            master.Category = dto.Category;
            master.Target = dto.Target;

            await _repo.UpdateMasterAsync(master);

            if (!string.Equals(oldCode?.Trim(), newCode, StringComparison.OrdinalIgnoreCase))
                _logger.LogInformation("Master model {Id} code changed {Old} -> {New}", id, oldCode, newCode);

            return ToMasterDto(master);
        }

        public async Task DeleteMasterAsync(int id) =>
            await _repo.DeleteMasterAsync(ToSapId(id));

        public async Task<bool> MasterExistsAsync(int id) =>
            await _repo.MasterExistsAsync(ToSapId(id));

        public async Task<bool> MasterCodeExistsAsync(string code) =>
            await _repo.MasterCodeExistsAsync(code);

        // ------------------------------------------------------------------
        // Line assignments
        // ------------------------------------------------------------------
        public async Task<IEnumerable<LineAssignmentDto>> GetAllAssignmentsAsync()
        {
            var rows = await _repo.GetAllLineAssignmentsAsync();
            return rows.Select(MapToDto).ToList();
        }

        public async Task<LineAssignmentDto> AssignModelToLineAsync(AssignModelToLineDto dto)
        {
            var created = await _repo.CreateAssignmentAsync(new LineModelAssignment
            {
                LineId = dto.LineId.ToString(),
                ModelMasterId = dto.ModelMasterId.ToString()
            });

            return await GetAssignmentDtoAsync(created.AssignmentId);
        }

        public async Task<LineAssignmentDto> ChangeLineModelAsync(ChangeLineModelDto dto)
        {
            var active = await _repo.GetActiveAssignmentForLineAsync(dto.LineId.ToString());
            if (active != null)
                await _repo.EndAssignmentAsync(active.AssignmentId, "Model Changed");

            return await AssignModelToLineAsync(new AssignModelToLineDto
            {
                ModelMasterId = dto.NewModelMasterId,
                LineId = dto.LineId
            });
        }

        public async Task<LineAssignmentDto> EndAssignmentAsync(int assignmentId, string reason = null)
        {
            await _repo.EndAssignmentAsync(assignmentId.ToString(), reason);
            return await GetAssignmentDtoAsync(assignmentId.ToString());
        }

        private async Task<LineAssignmentDto> GetAssignmentDtoAsync(string assignmentId)
        {
            var row = await _repo.GetAssignmentByIdAsync(assignmentId)
                ?? throw new KeyNotFoundException($"Assignment {assignmentId} not found");
            return MapToDto(row);
        }

        // ------------------------------------------------------------------
        // Bundle details
        // ------------------------------------------------------------------
        public async Task<InductionInlineBundleDetailsResponseDto> GetInductionInlineDetailsAsync(string date, string lineId)
        {
            var rows = await _repo.GetInductionInlineDetailsAsync(date, lineId);

            var bundles = rows.Select(r => new InductionInlineBundleDetailDto
            {
                BundleId = r.BundleId?.Trim() ?? "",
                RangeNo = r.RangeNo?.Trim() ?? "",
                JobCard = r.JobCard?.Trim() ?? "",
                WorkOrder = r.WorkOrder ?? "",
                CustomerName = r.CustomerName ?? "",
                PoNo = r.PoNo ?? "",
                Style = r.Style ?? "",
                FabricColor = r.FabricColor ?? "",
                Size = r.Size ?? "",
                Pieces = r.Pieces,
                InductionInline = ParseSapDateTime(r.InlineDate, r.InlineTime)
            })
            .OrderBy(b => b.RangeNo, NaturalStringComparer.Instance)
            .ThenBy(b => b.Size, SizeComparer.Instance)
            .ThenBy(b => b.BundleId, NaturalStringComparer.Instance)
            .ToList();

            return new InductionInlineBundleDetailsResponseDto
            {
                TotalBundles = bundles.Count,
                TotalPieces = bundles.Sum(b => b.Pieces),
                Bundles = bundles
            };
        }

        public async Task<AvailableBundleDetailsResponseDto> GetAvailableBundleDetailsAsync(string date, string lineId)
        {
            var rows = await _repo.GetAvailableBundleDetailsAsync(date, lineId);

            var bundles = rows.Select(r => new AvailableBundleDetailDto
            {
                BundleId = r.BundleId?.Trim() ?? "",
                RangeNo = r.RangeNo?.Trim() ?? "",
                JobCard = r.JobCard?.Trim() ?? "",
                WorkOrder = r.WorkOrder ?? "",
                CustomerName = r.CustomerName ?? "",
                PoNo = r.PoNo ?? "",
                Style = r.Style ?? "",
                FabricColor = r.FabricColor ?? "",
                Size = r.Size ?? "",
                Pieces = r.Pieces,
                ReceivedOn = ParseDecimalTimestamp(r.ReceivedRaw)
            })
            .GroupBy(b => b.BundleId)
            .Select(g => g.First())
            .OrderBy(b => b.RangeNo, NaturalStringComparer.Instance)
            .ThenBy(b => b.Size, SizeComparer.Instance)
            .ThenBy(b => b.BundleId, NaturalStringComparer.Instance)
            .ToList();

            return new AvailableBundleDetailsResponseDto
            {
                TotalBundles = bundles.Count,
                TotalPieces = bundles.Sum(b => b.Pieces),
                Bundles = bundles
            };
        }

        public async Task<OfflineBundleDetailsResponseDto> GetOfflineBundleDetailsAsync(string date, string lineId)
        {
            var rows = await _repo.GetOfflineBundleDetailsAsync(date, lineId);
            return ToOfflineResponse(rows);
        }

        public async Task<OfflineBundleDetailsResponseDto> GetWipOfflineBundleDetailsAsync(string date, string lineId)
        {
            var rows = await _repo.GetWipOfflineBundleDetailsAsync(date, lineId);
            return ToOfflineResponse(rows);
        }

        public async Task<List<WipOfflineRaw>> GetWipOfflineEfficiencyAsync(
            string date, string werks = null, string floorId = null, string lineId = null) =>
            await _repo.GetWipOfflineEfficiencyAsync(date, werks, floorId, lineId);

        // ------------------------------------------------------------------
        // Efficiency
        // ------------------------------------------------------------------
        public async Task<EfficiencyResponseDto> GetEfficiencyAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null)
        {
            var rawData = await _repo.GetHourlyEfficiencyAsync(date, werks, floorId, lineId);

            if (rawData == null || !rawData.Any())
            {
                return new EfficiencyResponseDto
                {
                    OverallEfficiency = 0,
                    Lines = new List<EfficiencyLineDto>()
                };
            }

            var inductedData = await _repo.GetHourlyInductedPiecesAsync(date, werks, floorId, lineId);
            var inductedByLine = inductedData
                .GroupBy(x => x.LineId)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(x => ToDisplayHour(x.Hour))
                          .ToDictionary(h => h.Key, h => h.Sum(x => x.Pieces)));

            // Cut paper totals (paper count, total pieces, available pieces)
            var cutData = await _repo.GetAvailableInductionAsync(date, werks, floorId, lineId);
            var cutByLine = cutData.ToDictionary(x => x.LineId);

            var lines = new List<EfficiencyLineDto>();

            foreach (var g in rawData.GroupBy(r => r.LineId))
            {
                var first = g.First();

                inductedByLine.TryGetValue(first.LineId, out var inductedByHour);
                inductedByHour ??= new Dictionary<int, int>();
                var totalInductedPieces = inductedByHour.Values.Sum();

                // cut is null when the line has no cut papers for this date
                cutByLine.TryGetValue(first.LineId, out var cut);

                var modelNames = (first.ModelName ?? "")
                    .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();

                var line = new EfficiencyLineDto
                {
                    LineId = int.TryParse(first.LineId, out var lid) ? lid : 0,
                    LineName = first.LineName,
                    ModelName = modelNames.Count > 0 ? string.Join(", ", modelNames) : "No Model",
                    ModelNames = modelNames,
                    Target = first.Target,
                    TotalInductionInline = totalInductedPieces,
                    TotalInductedPieces = totalInductedPieces,
                    AvailableInduction = cut?.AvailablePieces ?? 0,
                    CutPapers = cut?.CutPapers ?? 0,
                    TotalCutPaperPieces = cut?.TotalPieces ?? 0,
                    BalOffline = cut?.BalOfflinePieces ?? 0,
                    // Inline + Offline for today's cut papers
                    TotalInlineOffline = cut?.ScannedPieces ?? 0
                };

                // Apply the time rules: merge raw hours into display slots
                var piecesBySlot = g
                    .GroupBy(r => ToDisplayHour(r.Hour))
                    .ToDictionary(x => x.Key, x => x.Sum(r => r.Pieces));

                decimal hourlyTarget = line.Target > 0 ? line.Target / WorkingHours : 0m;
                decimal totalPieces = 0;

                for (int h = FirstHour; h <= LastHour; h++)
                {
                    if (h == BreakHour) continue;

                    piecesBySlot.TryGetValue(h, out var pcs);
                    inductedByHour.TryGetValue(h, out var inductedPcs);
                    totalPieces += pcs;

                    line.Hours.Add(new HourlyEfficiencyDto
                    {
                        Hour = h,
                        Pieces = pcs,
                        InductedPieces = inductedPcs,
                        Efficiency = hourlyTarget > 0
                            ? Math.Round(pcs / hourlyTarget * 100m, 1)
                            : 0m
                    });
                }

                line.DailyEfficiency = line.Target > 0
                    ? Math.Round(totalPieces / line.Target * 100m, 1)
                    : 0m;
                line.TotalOfflinePieces = totalPieces;

                lines.Add(line);
            }

            // Natural order: 1, 2, 3 ... 10, 11, 12
            lines = lines
                .OrderBy(l => l.LineName, NaturalStringComparer.Instance)
                .ThenBy(l => l.LineId)
                .ToList();

            var overallPieces = lines.Sum(l => l.Hours.Sum(h => h.Pieces));
            var overallTarget = lines.Sum(l => l.Target);

            return new EfficiencyResponseDto
            {
                OverallEfficiency = overallTarget > 0
                    ? Math.Round(overallPieces / overallTarget * 100m, 1)
                    : 0,
                Lines = lines
            };
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------
        private static string ToSapId(int id) => id.ToString();

        private static string NormalizeCode(string? code) => (code ?? "").Trim().ToUpperInvariant();

        // empty selection is stored as NULL
        private static string? NormalizeStyle(string? styleCode) =>
            string.IsNullOrWhiteSpace(styleCode) ? null : styleCode.Trim();

        private static void ValidateMasterInput(string code, string? name)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new InvalidOperationException("Module Code is required");
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Module Name is required");
        }

        private static ModelMasterDto ToMasterDto(ModelMaster m) => new()
        {
            ModelMasterId = int.TryParse(m.ModelMasterId, out var i) ? i : 0,
            ModelCode = m.ModelCode,
            ModelName = m.ModelName,
            ModelDescription = m.ModelDescription,
            Category = m.Category,
            Target = m.Target,
            IsActive = m.IsActive == "1"
        };

        private static LineAssignmentDto MapToDto(LineModelAssignment a) => new()
        {
            AssignmentId = int.TryParse(a.AssignmentId, out var aid) ? aid : 0,
            LineId = int.TryParse(a.LineId, out var lid) ? lid : 0,
            LineName = a.LineName ?? "",
            ModelMasterId = int.TryParse(a.ModelMasterId, out var mid) ? mid : 0,
            ModelCode = a.ModelCode ?? "",
            ModelName = a.ModelName ?? "",
            IsActive = a.IsActive == "1",
            //StartedAt = ParseDecimalTimestamp(Convert.ToDecimal(a.CreatedDate)),
            StartedAt = a.CreatedDate,

            EndReason = a.EndReason
        };

        private static OfflineBundleDetailsResponseDto ToOfflineResponse(IEnumerable<OfflineBundleRaw> rows)
        {
            var bundles = rows.Select(r => new OfflineBundleDetailDto
            {
                BundleId = r.BundleId?.Trim() ?? "",
                RangeNo = r.RangeNo?.Trim() ?? "",
                JobCard = r.JobCard?.Trim() ?? "",
                WorkOrder = r.WorkOrder ?? "",
                CustomerName = r.CustomerName ?? "",
                PoNo = r.PoNo ?? "",
                Style = r.Style ?? "",
                FabricColor = r.FabricColor ?? "",
                Size = r.Size ?? "",
                Pieces = r.Pieces,
                InductionInline = ParseSapDateTime(r.InlineDate, r.InlineTime),
                InductionOffline = ParseSapDateTime(r.OfflineDate, r.OfflineTime)
            })
            .OrderBy(b => b.RangeNo, NaturalStringComparer.Instance)
            .ThenBy(b => b.Size, SizeComparer.Instance)
            .ThenBy(b => b.BundleId, NaturalStringComparer.Instance)
            .ToList();

            return new OfflineBundleDetailsResponseDto
            {
                TotalBundles = bundles.Count,
                TotalPieces = bundles.Sum(b => b.Pieces),
                Bundles = bundles
            };
        }

        private static DateTime? ParseDecimalTimestamp(decimal value)
        {
            if (value <= 0) return null;
            var s = decimal.Truncate(value).ToString("0").PadLeft(14, '0');
            return ParseExactTimestamp(s);
        }

        private static DateTime? ParseSapDateTime(string? date, string? time)
        {
            date = date?.Trim();
            time = time?.Trim();
            if (string.IsNullOrEmpty(date) || date == "0" || date == "00000000") return null;

            time = string.IsNullOrEmpty(time) || time == "0" ? "000000" : time.PadLeft(6, '0');
            return ParseExactTimestamp(date + time);
        }

        private static DateTime? ParseExactTimestamp(string value) =>
            DateTime.TryParseExact(value, "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ? dt : null;

        private static int ToDisplayHour(int rawHour)
        {
            if (rawHour < FirstHour) return FirstHour;
            if (rawHour > LastHour) return LastHour;
            if (rawHour == BreakHour) return BreakHour - 1;   // break scans -> 12 slot
            return rawHour;
        }
    }
}