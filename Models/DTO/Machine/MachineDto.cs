// Models/DTO/Machine/MachineDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine
{
    public class MachineDto
    {
        // Properties
        public int MachineId { get; set; }
        public string MachineTagno { get; set; } = null!;
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineCategory { get; set; }
        public int? TypeId { get; set; }
        public string? TypeName { get; set; }
        public int? BrandId { get; set; }
        public string? BrandName { get; set; }
        public int? CurrentLineId { get; set; }  // Changed from LineId
        public string? CurrentLineName { get; set; }  // Changed from LineName
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }

        public string? CreatedBy { get; set; }
        public string? CreatedIp { get; set; }
        public string? ModifiedBy { get; set; }
        public string? ModifiedIp { get; set; }
        public DateTime? ModifiedDate { get; set; }

        // Parameterless constructor
        public MachineDto() { }

        // Constructor matching your MachineService usage with positional parameters
        public MachineDto(
            int machineId,
            string? machineName,
            string? machineModel,
            string? machineTagno,
            string? machineCategory,
            int? typeId,
            string? typeName,
            int? brandId,
            string? brandName,
            int? currentLineId,      // Changed from lineId
            string? currentLineName)  // Changed from lineName
        {
            MachineId = machineId;
            MachineName = machineName;
            MachineModel = machineModel;
            MachineTagno = machineTagno ?? string.Empty;
            MachineCategory = machineCategory;
            TypeId = typeId;
            TypeName = typeName;
            BrandId = brandId;
            BrandName = brandName;
            CurrentLineId = currentLineId;
            CurrentLineName = currentLineName;
        }
    }
}