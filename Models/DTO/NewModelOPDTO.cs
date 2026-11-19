namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    public class OperationMaster
    {
        public string OpMId { get; set; } = string.Empty;     // OP_M_ID        CHAR(10)
        public string OpName { get; set; } = string.Empty;    // OP_NAME        CHAR(100)
        public decimal OpSam { get; set; }                    // OP_SAM         DEC(12,2)
        public decimal OpRate { get; set; }                   // OP_RATE        DEC(12,2)
        public string? MachineType { get; set; }              // MACHINE_TYPE   CHAR(100)
        public DateTime? CreatedDate { get; set; }            // CREATED_DATE   TIMESTAMP
        public decimal OpOperatorReq { get; set; }

        // MACHINE_TYPE   CHAR(100)
        public string? MachineTypeName { get; set; }          // add this line (joined from zpp_vs_machtyp, not a column)// OP_OPERATOR_REQ DEC(12,2)
    }


    public class NewModelOperation
    {
        public string MdlOpId { get; set; } = string.Empty;   // MDL_OP_ID      CHAR(10)
        public string MdlMstrId { get; set; } = string.Empty; // MDL_MSTRID     CHAR(10)
        public string OpMId { get; set; } = string.Empty;     // OP_M_ID        CHAR(10)
        public int SeqOrdr { get; set; }                      // SEQ_ORDR       INTEGER
        public decimal OpSam { get; set; }                    // OP_SAM         DEC(12,2)
        public decimal OpRate { get; set; }                   // OP_RATE        DEC(12,2)
        public decimal OpOperatorReq { get; set; }            // OP_OPERATOR_REQ DEC(12,2)
        public string IsActive { get; set; } = "1";           // IS_ACTIVE      CHAR(3)
        public DateTime? CreatedDate { get; set; }            // CREATED_DATE   TIMESTAMP
        public string? Username { get; set; }                 // USERNAME       CHAR(10)
    }


    public class ModelOperationMachine
    {
        public string MlomId { get; set; } = string.Empty;    // MLOM_ID        CHAR(10)
        public string AsgId { get; set; } = string.Empty;     // ASG_ID         CHAR(10)
        public string MdlOpId { get; set; } = string.Empty;   // MDL_OP_ID      CHAR(10)
        public string MachineId { get; set; } = string.Empty; // MACHINE_ID     CHAR(10)
        public DateTime? CreatedDate { get; set; }     // CREATED_DATE   TIMESTAMP
        public string IsAddMch { get; set; } = string.Empty;
    }

    // <summary>zpp_vs_machines — machine registry(existing table).</summary>
    public class VsMachine
    {
        public string MachineId { get; set; } = "";
        public string? BrandId { get; set; }
        public string? TypeId { get; set; }
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineTagNo { get; set; }
        public string? MachineCategory { get; set; }
        public string? CurrentId { get; set; }
    }
}
