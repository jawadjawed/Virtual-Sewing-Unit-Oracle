//using System.ComponentModel.DataAnnotations;

//namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation
//{
//    public class NewMachineAssignmentDto
//    {
//        public string MlomId { get; set; } = string.Empty;
//        public string AsgId { get; set; } = string.Empty;
//        public string MdlOpId { get; set; } = string.Empty;
//        public int SeqOrdr { get; set; }
//        public string OpName { get; set; } = string.Empty;
//        public string MachineId { get; set; } = string.Empty;
//        public string? MachineName { get; set; }
//        public string? MachineTagNo { get; set; }
//        public string? MachineModel { get; set; }
//        public DateTime? CreatedDate { get; set; }
//    }

//    public class
//    
//    {
//        public string MachineId { get; set; } = string.Empty;
//        public string? MachineName { get; set; }
//        public string? MachineModel { get; set; }
//        public string? MachineTagNo { get; set; }
//        public string? MachineCategory { get; set; }
//        public string? TypeId { get; set; }
//        public string? CurrentId { get; set; }

//        /// <summary>True when the machine type matches the operation's MACHINE_TYPE.</summary>
//        public bool TypeMatches { get; set; }
//    }

//    public class NewAssignMachineDto
//    {
//        [Required]
//        public string AsgId { get; set; } = string.Empty;

//        [Required]
//        public string MdlOpId { get; set; } = string.Empty;

//        [Required]
//        public string MachineId { get; set; } = string.Empty;
//    }

//    public class newMachineTypeLookupDto
//    {
//        public string TypeId { get; set; } = "";
//        public string TypeName { get; set; } = "";
//    }

//    public class NewNewAssignMachineDto
//    {
//        [Required]
//        public string AsgId { get; set; } = string.Empty;

//        [Required]
//        public string MdlOpId { get; set; } = string.Empty;

//        [Required]
//        public string MachineId { get; set; } = string.Empty;
//    }
//    public class NewMachineTypeLookupDto
//    {
//        public string TypeId { get; set; } = "";
//        public string TypeName { get; set; } = "";
//    }


//    public class NewOperationDto
//    {
//        public string OpMId { get; set; } = string.Empty;
//        public string OpName { get; set; } = string.Empty;
//        public decimal OpSam { get; set; }
//        public decimal OpRate { get; set; }
//        public string? MachineType { get; set; }
//        public decimal OpOperatorReq { get; set; }
//        public DateTime? CreatedDate { get; set; }

//        public string? MachineTypeName { get; set; }   // add this line
//        /// <summary>How many active model-operation mappings use this operation.</summary>
//        public int ModelUsageCount { get; set; }
//    }

//    public class NewCreateOperationDto
//    {
//        [Required, MaxLength(100)]
//        public string OpName { get; set; } = string.Empty;

//        [Range(0, 9999999999.99)]
//        public decimal OpSam { get; set; }

//        [Range(0, 9999999999.99)]
//        public decimal OpRate { get; set; }

//        [MaxLength(100)]
//        public string? MachineType { get; set; }

//        [Range(0, 9999999999.99)]
//        public decimal OpOperatorReq { get; set; } = 1;
//    }

//    public class NewUpdateOperationDto
//    {
//        [Required, MaxLength(100)]
//        public string OpName { get; set; } = string.Empty;

//        [Range(0, 9999999999.99)]
//        public decimal OpSam { get; set; }

//        [Range(0, 9999999999.99)]
//        public decimal OpRate { get; set; }

//        [MaxLength(100)]
//        public string? MachineType { get; set; }

//        [Range(0, 9999999999.99)]
//        public decimal OpOperatorReq { get; set; }
//    }

//    public class NewOperationMaster
//    {
//        public string OpMId { get; set; } = string.Empty;
//        public string OpName { get; set; } = string.Empty;
//        public decimal OpSam { get; set; }
//        public decimal OpRate { get; set; }
//        public string? MachineType { get; set; }
//        public DateTime? CreatedDate { get; set; }
//        public decimal OpOperatorReq { get; set; }

//        // MACHINE_TYPE   CHAR(100)
//        public string? MachineTypeName { get; set; }
//    }
//}using System.ComponentModel.DataAnnotations;

using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation
{
    // ------------------------------------------------------------------
    // Machine assignments
    // ------------------------------------------------------------------
    public class NewMachineAssignmentDto
    {
        public string MlomId { get; set; } = string.Empty;
        public string AsgId { get; set; } = string.Empty;
        public string MdlOpId { get; set; } = string.Empty;
        public int SeqOrdr { get; set; }
        public string OpName { get; set; } = string.Empty;
        public string MachineId { get; set; } = string.Empty;
        public string? MachineName { get; set; }
        public string? MachineTagNo { get; set; }
        public string? MachineModel { get; set; }
        public DateTime? CreatedDate { get; set; }
        //public char IsAddMch { get; set; }
        public string IsAddMch { get; set; } = string.Empty;
    }
    public class MachineAssignmentSearchDto
    {
        public string MachineId { get; set; } = string.Empty;
        public string? MachineTagNo { get; set; }
        public string? MachineName { get; set; }

        public string? MlomId { get; set; }
        public string? AsgId { get; set; }
        public string? MdlOpId { get; set; }

        public string? OpMId { get; set; }
        public string? OperationName { get; set; }

        public string? ModelMasterId { get; set; }
        public string? ModelCode { get; set; }
        public string? ModelName { get; set; }

        public string? LineId { get; set; }
        public string? LineName { get; set; }

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public string? AssignmentActive { get; set; }
    }

    public class NewAvailableMachineDto
    {
        public string MachineId { get; set; } = string.Empty;
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineTagNo { get; set; }
        public string? MachineCategory { get; set; }
        public string? TypeId { get; set; }
        public string? CurrentId { get; set; }

        /// <summary>True when the machine type is one of the operation's allowed machine types.</summary>
        public bool TypeMatches { get; set; }
    }

    public class NewAssignMachineDto
    {
        [Required]
        public string AsgId { get; set; } = string.Empty;

        [Required]
        public string MdlOpId { get; set; } = string.Empty;

        [Required]
        public string MachineId { get; set; } = string.Empty;
        public string IsAddMch { get; set; } = string.Empty;
    }

    // ------------------------------------------------------------------
    // Machine type lookup
    // ------------------------------------------------------------------
    public class NewMachineTypeLookupDto
    {
        public string TypeId { get; set; } = "";
        public string TypeName { get; set; } = "";
    }

    /// <summary>
    /// LEGACY duplicate (lowercase "n"). Kept ONLY so INewOperationRepository / its implementation
    /// keep compiling if they still return this type. Once you have renamed it to
    /// NewMachineTypeLookupDto in the repository (Find &amp; Replace, match case) delete this class.
    /// </summary>
    public class newMachineTypeLookupDto
    {
        public string TypeId { get; set; } = "";
        public string TypeName { get; set; } = "";
    }

    // ------------------------------------------------------------------
    // Operations
    // ------------------------------------------------------------------
    public class NewOperationDto
    {
        public string OpMId { get; set; } = string.Empty;
        public string OpName { get; set; } = string.Empty;
        public decimal OpSam { get; set; }
        public decimal OpRate { get; set; }

        /// <summary>Id of the primary (first) machine type. Kept for backward compatibility.</summary>
        public string? MachineType { get; set; }

        /// <summary>Comma-joined names of all allowed machine types, e.g. "Single Needle, Overlock".</summary>
        public string? MachineTypeName { get; set; }

        /// <summary>All allowed machine types for this operation.</summary>
        public List<NewMachineTypeLookupDto> MachineTypes { get; set; } = new();

        public decimal OpOperatorReq { get; set; }
        public DateTime? CreatedDate { get; set; }

        /// <summary>How many model-operation mappings use this operation.</summary>
        public int ModelUsageCount { get; set; }
    }

    public class NewCreateOperationDto
    {
        [Required, MaxLength(100)]
        public string OpName { get; set; } = string.Empty;

        [Range(0, 9999999999.99)]
        public decimal OpSam { get; set; }

        [Range(0, 9999999999.99)]
        public decimal OpRate { get; set; }

        /// <summary>Preferred: one or more machine type ids.</summary>
        public List<string>? MachineTypes { get; set; }

        /// <summary>Legacy single machine type, used only when MachineTypes is empty.</summary>
        [MaxLength(100)]
        public string? MachineType { get; set; }

        [Range(0, 9999999999.99)]
        public decimal OpOperatorReq { get; set; } = 1;
    }

    public class NewUpdateOperationDto
    {
        [Required, MaxLength(100)]
        public string OpName { get; set; } = string.Empty;

        [Range(0, 9999999999.99)]
        public decimal OpSam { get; set; }

        [Range(0, 9999999999.99)]
        public decimal OpRate { get; set; }

        /// <summary>Preferred: one or more machine type ids.</summary>
        public List<string>? MachineTypes { get; set; }

        /// <summary>Legacy single machine type, used only when MachineTypes is empty.</summary>
        [MaxLength(100)]
        public string? MachineType { get; set; }

        [Range(0, 9999999999.99)]
        public decimal OpOperatorReq { get; set; }
    }

    /// <summary>One ROW of ZPP_VS_OP_MASTER. An operation with N machine types is stored as N rows.</summary>
    public class NewOperationMaster
    {
        public string OpMId { get; set; } = string.Empty;
        public string OpName { get; set; } = string.Empty;
        public decimal OpSam { get; set; }
        public decimal OpRate { get; set; }
        public string? MachineType { get; set; }
        public DateTime? CreatedDate { get; set; }
        public decimal OpOperatorReq { get; set; }

        // display name of MachineType (joined from zpp_vs_machtyp)
        public string? MachineTypeName { get; set; }
    }
}
