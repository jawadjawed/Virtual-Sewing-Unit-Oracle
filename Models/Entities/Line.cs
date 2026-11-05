namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class Line
    {
        public int LineId { get; set; }
        public string LineName { get; set; } = string.Empty;
        public string Werks { get; set; } = string.Empty;
        public string FloorId { get; set; } = string.Empty;
        public List<Machine> Machines { get; set; } = new();

        public string UnitId { get; set; } = string.Empty;

        // Non-mapped, display only
        public string UnitName { get; set; } = string.Empty;
        public int MachineCount { get; set; }
    }
}