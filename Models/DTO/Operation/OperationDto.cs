//// Models/DTO/Operation/OperationDto.cs
//namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
//{
//    public class OperationDto
//    {
//        public int OperationId { get; set; }
//        public string OperationName { get; set; } = null!;
//        public decimal? OperationSam { get; set; }
//        public decimal? OperationRate { get; set; }
//        public int? MachineId { get; set; }
//        public string? MachineName { get; set; }
//        public string? MachineModel { get; set; }
//        public string? MachineTagno { get; set; }
//        public string MachineStatus { get; set; } = "UNASSIGNED";
//        public DateTime? MachineAssignedDate { get; set; }
//        public string? MachineAssignedBy { get; set; }

//        // Parameterless constructor
//        public OperationDto() { }

//        // Constructor with 8 arguments (for existing code compatibility)
//        public OperationDto(
//            int operationId,
//            string operationName,
//            decimal? operationSam,
//            decimal? operationRate,
//            int? machineId,
//            string? machineName,
//            string? machineModel,
//            string? machineTagno)
//        {
//            OperationId = operationId;
//            OperationName = operationName;
//            OperationSam = (decimal?)operationSam;
//            OperationRate = operationRate;
//            MachineId = machineId;
//            MachineName = machineName;
//            MachineModel = machineModel;
//            MachineTagno = machineTagno;
//        }
//    }
//}




namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
{
    public class OperationDto
    {
        public int OperationId { get; set; }
        public string OperationName { get; set; } = null!;
        public decimal? OperationSam { get; set; }
        public decimal? OperationRate { get; set; }
        public int? MachineId { get; set; }
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineTagno { get; set; }
        public string MachineStatus { get; set; } = "UNASSIGNED";
        public DateTime? MachineAssignedDate { get; set; }
        public string? MachineAssignedBy { get; set; }

        // NEW: model this operation is currently mapped to (most recent active mapping)
        public int? ModelMasterId { get; set; }
        public string? ModelCode { get; set; }
        public string? ModelName { get; set; }

        // NEW: line the model above is currently assigned to (most recent active assignment)
        public int? LineId { get; set; }
        public string? LineName { get; set; }

        // Parameterless constructor
        public OperationDto() { }

        // Constructor with 8 arguments (kept for existing code compatibility)
        public OperationDto(
            int operationId,
            string operationName,
            decimal? operationSam,
            decimal? operationRate,
            int? machineId,
            string? machineName,
            string? machineModel,
            string? machineTagno)
        {
            OperationId = operationId;
            OperationName = operationName;
            OperationSam = operationSam;
            OperationRate = operationRate;
            MachineId = machineId;
            MachineName = machineName;
            MachineModel = machineModel;
            MachineTagno = machineTagno;
        }

        // NEW: constructor including model/line fields (used by MapOperationFromDynamic)
        public OperationDto(
            int operationId,
            string operationName,
            decimal? operationSam,
            decimal? operationRate,
            int? machineId,
            string? machineName,
            string? machineModel,
            string? machineTagno,
            int? modelMasterId,
            string? modelCode,
            string? modelName,
            int? lineId,
            string? lineName)
            : this(operationId, operationName, operationSam, operationRate, machineId, machineName, machineModel, machineTagno)
        {
            ModelMasterId = modelMasterId;
            ModelCode = modelCode;
            ModelName = modelName;
            LineId = lineId;
            LineName = lineName;
        }
    }
}