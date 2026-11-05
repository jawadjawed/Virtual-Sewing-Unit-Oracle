namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Line
{
    public class LineDto
    {
        public int LineId { get; set; }
        public string LineName { get; set; } = string.Empty;
        public string Werks { get; set; } = string.Empty;
        public string FloorId { get; set; } = string.Empty;
        public int MachineCount { get; set; }
        public List<MachineSummaryDto> AssignedMachines { get; set; } = new();
        public string UnitId { get; set; } = string.Empty;
        public string UnitName { get; set; } = string.Empty;
    }

    public class MachineSummaryDto
    {
        public int MachineId { get; set; }
        public string MachineName { get; set; } = string.Empty;
        public string MachineModel { get; set; } = string.Empty;
        public string MachineTagNo { get; set; } = string.Empty;
        public string MachineCategory { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
    }
}
