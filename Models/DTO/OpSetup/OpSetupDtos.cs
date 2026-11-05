namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.OpSetup
{
    // ---------- Operation master (ZPP_VS_OP_MASTER) ----------
    public class OpMasterDto
    {
        public int OpMasterId { get; set; }
        public string OpName { get; set; } = "";
        public decimal? OpSam { get; set; }
        public decimal? OpRate { get; set; }
        public decimal? OperatorReq { get; set; }
        /// <summary>Comma separated ZPP_VS_MACHINES.TYPE_ID values, e.g. "3,7". Empty = any machine.</summary>
        public string? MachineType { get; set; }
        public int ModelUsageCount { get; set; }
    }

    public class OpMasterFilterDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? SearchTerm { get; set; }
        public string? MachineTypeId { get; set; }
    }

    public class SaveOpMasterDto
    {
        public int OpMasterId { get; set; }          // 0 on create
        public string OpName { get; set; } = "";
        public decimal? OpSam { get; set; }
        public decimal? OpRate { get; set; }
        public decimal? OperatorReq { get; set; }
        public string? MachineType { get; set; }
    }

    public class MachineTypeLookupDto
    {
        public string TypeId { get; set; } = "";
        public string TypeName { get; set; } = "";
    }

    public class OpLineLookupDto
    {
        public int LineId { get; set; }
        public string LineName { get; set; } = "";
    }

    // ---------- Model operations (ZPP_VS_MODL_OP_N) ----------
    public class ModelOpDto
    {
        public int MdlOpId { get; set; }
        public int ModelMasterId { get; set; }
        public int OpMasterId { get; set; }
        public string OpName { get; set; } = "";
        public int SeqOrder { get; set; }
        public decimal OpSam { get; set; }
        public decimal OpRate { get; set; }
        public decimal OperatorReq { get; set; }
        public string? MachineType { get; set; }
        public bool IsActive { get; set; }
    }

    public class AddModelOpsDto
    {
        public int ModelMasterId { get; set; }
        /// <summary>The same OpMasterId may appear more than once (same operation, several times in a model).</summary>
        public List<int> OpMasterIds { get; set; } = new();
    }

    public class UpdateModelOpDto
    {
        public decimal? OpSam { get; set; }
        public decimal? OpRate { get; set; }
        public decimal? OperatorReq { get; set; }
    }

    // ---------- Line setup (assignment -> operations -> machines) ----------
    public class LineSetupAssignmentDto
    {
        public int AsgId { get; set; }
        public int LineId { get; set; }
        public string LineName { get; set; } = "";
        public int ModelMasterId { get; set; }
        public string ModelCode { get; set; } = "";
        public string ModelName { get; set; } = "";
        public List<LineSetupOperationDto> Operations { get; set; } = new();
    }

    public class LineSetupOperationDto
    {
        public int MdlOpId { get; set; }
        public int OpMasterId { get; set; }
        public string OpName { get; set; } = "";
        public int SeqOrder { get; set; }
        public decimal OpSam { get; set; }
        public decimal OperatorReq { get; set; }
        public string? MachineType { get; set; }
        public List<MappedMachineDto> Machines { get; set; } = new();
    }

    public class MappedMachineDto
    {
        public int MlomId { get; set; }
        public int MachineId { get; set; }
        public string? MachineTagno { get; set; }
        public string? MachineName { get; set; }
        public DateTime? StartDate { get; set; }
        /// <summary>True when an employee is scanned in on this machine; it cannot be released.</summary>
        public bool HasActiveScan { get; set; }
    }

    public class AvailableMachineDto
    {
        public int MachineId { get; set; }
        public string? MachineTagno { get; set; }
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
    }

    public class MapMachineDto
    {
        public int AsgId { get; set; }
        public int MdlOpId { get; set; }
        public int MachineId { get; set; }
    }
}
