
//using Virtual_Sweing_Unit_Web_Based.Data.Repository;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
//using Virtual_Sweing_Unit_Web_Based.Models.Dtos;
//using Virtual_Sweing_Unit_Web_Based.Models.Entities;
//using Virtual_Sweing_Unit_Web_Based.Models.Exceptions;
//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public class LineService : ILineService
//    {
//        private readonly ILineRepository _repo;

//        public LineService(ILineRepository repo) => _repo = repo;

//        public async Task<IEnumerable<LineDto>> GetAllLinesAsync(string? werks, string? floorId)
//        {
//            var lines = await _repo.GetAllWithMachineCountAsync(werks, floorId);
//            return lines.Select(MapToDto);
//        }

//        public async Task<LineDto?> GetLineByIdAsync(int id)
//        {
//            var line = await _repo.GetByIdAsync(id);
//            return line == null ? null : MapToDto(line);
//        }

//        public async Task<IEnumerable<MachineDto>> GetAssignedMachinesAsync(int lineId)
//        {
//            var machines = await _repo.GetMachinesAssignedToLineAsync(lineId);
//            return machines.Select(MapMachineDto);
//        }

//        public async Task<LineDto> CreateLineAsync(CreateLineDto dto)
//        {
//            if (await _repo.NameExistsAsync(dto.LineName))
//                throw new ArgumentException("A line with this name already exists.");

//            var line = new Line
//            {
//                LineName = dto.LineName,
//                Werks = dto.Werks ?? string.Empty,
//                FloorId = dto.FloorId ?? string.Empty
//            };

//            line = await _repo.CreateAsync(line);
//            return MapToDto(line);
//        }

//        public async Task UpdateLineAsync(UpdateLineDto dto)
//        {
//            if (!await _repo.ExistsAsync(dto.LineId))
//                throw new ArgumentException("Line not found.");

//            if (await _repo.NameExistsAsync(dto.LineName, dto.LineId))
//                throw new ArgumentException("Another line with this name already exists.");

//            var line = new Line
//            {
//                LineId = dto.LineId,
//                LineName = dto.LineName,
//                Werks = dto.Werks ?? string.Empty,
//                FloorId = dto.FloorId ?? string.Empty
//            };
//            await _repo.UpdateAsync(line);
//        }

//        //public async Task DeleteLineAsync(int id)
//        //{
//        //    if (!await _repo.ExistsAsync(id))
//        //        throw new ArgumentException("Line not found.");
//        //    await _repo.DeleteAsync(id);
//        //}

//        public async Task DeleteLineAsync(int id)
//        {
//            if (!await _repo.ExistsAsync(id))
//                throw new ArgumentException("Line not found.");

//            var usages = await _repo.GetActiveUsageForLineAsync(id);
//            if (usages.Count > 0)
//                throw new MachineInUseException(
//                    $"Cannot delete this line: {usages.Select(u => u.MachineTagno).Distinct().Count()} machine(s) are in use by active model operations.",
//                    usages);

//            await _repo.DeleteAsync(id);
//        }
//        public async Task<IEnumerable<MachineDto>> GetAvailableMachinesAsync()
//        {
//            var machines = await _repo.GetAvailableMachinesAsync();
//            return machines.Select(MapMachineDto);
//        }

//        //public async Task AssignMachineAsync(int lineId, int machineId)
//        //{
//        //    if (!await _repo.ExistsAsync(lineId))
//        //        throw new ArgumentException("Line not found.");
//        //    await _repo.AssignMachineToLineAsync(lineId, machineId);
//        //}
//        public async Task AssignMachineAsync(int lineId, int machineId)
//        {
//            if (!await _repo.ExistsAsync(lineId))
//                throw new ArgumentException("Line not found.");

//            // Stale/active operation links on another line would corrupt the data
//            var usages = await _repo.GetActiveMachineUsageAsync(machineId);
//            if (usages.Count > 0)
//                throw new MachineInUseException(BuildMessage(usages, "assigned to this line"), usages);

//            await _repo.AssignMachineToLineAsync(lineId, machineId);
//        }
//        //public async Task RemoveMachineAsync(int lineId, int machineId)
//        //{
//        //    if (!await _repo.ExistsAsync(lineId))
//        //        throw new ArgumentException("Line not found.");
//        //    await _repo.RemoveMachineFromLineAsync(lineId, machineId);
//        //}
//        public async Task RemoveMachineAsync(int lineId, int machineId)
//        {
//            if (!await _repo.ExistsAsync(lineId))
//                throw new ArgumentException("Line not found.");

//            var usages = await _repo.GetActiveMachineUsageAsync(machineId);
//            if (usages.Count > 0)
//                throw new MachineInUseException(BuildMessage(usages, "removed from this line"), usages);

//            await _repo.RemoveMachineFromLineAsync(lineId, machineId);
//        }

//        private static string BuildMessage(IReadOnlyList<MachineUsageDto> usages, string action)
//        {
//            var u = usages[0];
//            var more = usages.Count > 1 ? $" (+{usages.Count - 1} more)" : "";
//            return $"Machine {u.MachineTagno} cannot be {action}: it is in use in " +
//                   $"operation '{u.OperationName}', model '{u.ModelCode}', line '{u.LineName}'{more}.";
//        }


//        public Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetFilterOptionsAsync()
//            => _repo.GetDistinctPlantsAndFloorsAsync();

//        // ---- Mappers ----
//        //private static LineDto MapToDto(Line line) => new()
//        //{
//        //    LineId = line.LineId,
//        //    LineName = line.LineName,
//        //    Werks = line.Werks,
//        //    FloorId = line.FloorId,
//        //    MachineCount = line.MachineCount
//        //};
//        private static LineDto MapToDto(Line line) => new()
//        {
//            LineId = line.LineId,
//            LineName = line.LineName,
//            Werks = line.Werks,
//            FloorId = line.FloorId,
//            UnitId = line.UnitId,
//            UnitName = line.UnitName,
//            MachineCount = line.MachineCount
//        };
//        private static MachineDto MapMachineDto(Machine m) => new()
//        {
//            MachineId = m.MachineId,
//            MachineTagno = m.MachineTagno,
//            MachineName = m.MachineName,
//            MachineModel = m.MachineModel,
//            MachineCategory = m.MachineCategory,
//            BrandName = m.Brand?.BrandName,
//            TypeName = m.Type?.TypeName
//        };
//    }
//}
using System.Text.RegularExpressions;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Dtos;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;
using Virtual_Sweing_Unit_Web_Based.Models.Exceptions;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    
    public class LineService : ILineService
    {
     
        private const int MaxLineNameLength = 30;

        private readonly ILineRepository _repo;

        public LineService(ILineRepository repo) => _repo = repo;

        // ====================== LINES ======================

        public async Task<IEnumerable<LineDto>> GetAllLinesAsync(string? werks, string? floorId, string? search = null)
        {
            // Repository already returns lines in natural order (Line 2, Line 10, Line 10 A ...).
            var lines = (await _repo.GetAllWithMachineCountAsync(werks, floorId)).Select(MapToDto);

            if (!string.IsNullOrWhiteSpace(search))
            {
                // Whitespace-insensitive: "10a" and "line10a" both match "Line 10 A". Also matches unit name.
                var term = StripSpaces(search);
                lines = lines.Where(l =>
                       StripSpaces(l.LineName).Contains(term, StringComparison.OrdinalIgnoreCase)
                    || StripSpaces(l.UnitName).Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            return lines.ToList();
        }

        public async Task<LineDto?> GetLineByIdAsync(int id)
        {
            var line = await _repo.GetByIdAsync(id);
            return line == null ? null : MapToDto(line);
        }

        public async Task<LineDto> CreateLineAsync(CreateLineDto dto)
        {
            var name = NormalizeName(dto.LineName);

            if (await _repo.NameExistsAsync(name))
                throw new ArgumentException("A line with this name already exists.");

            var line = new Line
            {
                LineName = name,
                Werks = dto.Werks?.Trim() ?? string.Empty,
                FloorId = dto.FloorId?.Trim() ?? string.Empty
            };

            line = await _repo.CreateAsync(line);
            return MapToDto(line);
        }

        public async Task UpdateLineAsync(UpdateLineDto dto)
        {
            var name = NormalizeName(dto.LineName);

            if (!await _repo.ExistsAsync(dto.LineId))
                throw new ArgumentException("Line not found.");

            if (await _repo.NameExistsAsync(name, dto.LineId))
                throw new ArgumentException("Another line with this name already exists.");

            var line = new Line
            {
                LineId = dto.LineId,
                LineName = name,
                Werks = dto.Werks?.Trim() ?? string.Empty,
                FloorId = dto.FloorId?.Trim() ?? string.Empty
            };

            await _repo.UpdateAsync(line);
        }

        public async Task DeleteLineAsync(int id)
        {
            if (!await _repo.ExistsAsync(id))
                throw new ArgumentException("Line not found.");

            var usages = await _repo.GetActiveUsageForLineAsync(id);
            if (usages.Count > 0)
                throw new MachineInUseException(
                    $"Cannot delete this line: {usages.Select(u => u.MachineTagno).Distinct().Count()} machine(s) are in use by active model operations.",
                    usages);

            // Repository re-checks machines / assignments / cut paper inside a transaction
            // and throws InvalidOperationException with a user-readable message.
            await _repo.DeleteAsync(id);
        }

        public Task<(IEnumerable<string> Plants, IEnumerable<string> Floors)> GetFilterOptionsAsync()
            => _repo.GetDistinctPlantsAndFloorsAsync();

        // ====================== MACHINES ======================

        public async Task<IEnumerable<MachineDto>> GetAvailableMachinesAsync()
        {
            var machines = await _repo.GetAvailableMachinesAsync();
            return machines.Select(MapMachineDto);
        }

        public async Task<IEnumerable<MachineDto>> GetAssignedMachinesAsync(int lineId)
        {
            var machines = await _repo.GetMachinesAssignedToLineAsync(lineId);
            return machines.Select(MapMachineDto);
        }

        public async Task AssignMachineAsync(int lineId, int machineId)
        {
            if (!await _repo.ExistsAsync(lineId))
                throw new ArgumentException("Line not found.");

            // Stale/active operation links on another line would corrupt the data
            var usages = await _repo.GetActiveMachineUsageAsync(machineId);
            if (usages.Count > 0)
                throw new MachineInUseException(BuildMessage(usages, "assigned to this line"), usages);

            await _repo.AssignMachineToLineAsync(lineId, machineId);
        }

        public async Task RemoveMachineAsync(int lineId, int machineId)
        {
            if (!await _repo.ExistsAsync(lineId))
                throw new ArgumentException("Line not found.");

            var usages = await _repo.GetActiveMachineUsageAsync(machineId);
            if (usages.Count > 0)
                throw new MachineInUseException(BuildMessage(usages, "removed from this line"), usages);

            await _repo.RemoveMachineFromLineAsync(lineId, machineId);
        }

        // ====================== HELPERS ======================

        private static string BuildMessage(IReadOnlyList<MachineUsageDto> usages, string action)
        {
            var u = usages[0];
            var more = usages.Count > 1 ? $" (+{usages.Count - 1} more)" : "";
            return $"Machine {u.MachineTagno} cannot be {action}: it is in use in " +
                   $"operation '{u.OperationName}', model '{u.ModelCode}', line '{u.LineName}'{more}.";
        }

        /// Trim, collapse inner whitespace, reject empty / too long. Any text is allowed
        /// ("Line 10 A", "Sample Line", ...): the name is display text, LINE_ID is the identity.
        private static string NormalizeName(string? name)
        {
            var n = Regex.Replace((name ?? string.Empty).Trim(), @"\s+", " ");
            if (n.Length == 0)
                throw new ArgumentException("Line name is required.");
            if (n.Length > MaxLineNameLength)
                throw new ArgumentException($"Line name cannot exceed {MaxLineNameLength} characters.");
            return n;
        }

        private static string StripSpaces(string? s) =>
            string.IsNullOrEmpty(s) ? string.Empty : new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray());

        // ====================== MAPPERS ======================

        private static LineDto MapToDto(Line line) => new()
        {
            LineId = line.LineId,
            LineName = line.LineName,
            Werks = line.Werks,
            FloorId = line.FloorId,
            UnitId = line.UnitId,
            UnitName = line.UnitName,
            MachineCount = line.MachineCount
        };

        private static MachineDto MapMachineDto(Machine m) => new()
        {
            MachineId = m.MachineId,
            MachineTagno = m.MachineTagno,
            MachineName = m.MachineName,
            MachineModel = m.MachineModel,
            MachineCategory = m.MachineCategory,
            BrandName = m.Brand?.BrandName,
            TypeName = m.Type?.TypeName
        };
    }
}