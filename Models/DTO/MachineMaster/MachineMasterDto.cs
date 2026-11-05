namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.MachineMaster
{
    public class MachineMasterDto
    {
        public int MachineId { get; set; }
        public string MachineTagNo { get; set; }
        public string MachineName { get; set; }
        public string MachineModel { get; set; }
        public string LineNo { get; set; }
        public string LineName { get; set; }
        public string OperationName { get; set; }
        public string ModelName { get; set; }
        public string ModelDescription { get; set; }
        public bool IsActive { get; set; }
    }
}