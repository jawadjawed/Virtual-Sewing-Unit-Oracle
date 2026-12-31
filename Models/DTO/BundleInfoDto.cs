namespace CMT_Offline_Testing.Models.DTOs
{
    public class BundleInfoDto
    {
       
        public long CmtId { get; set; }

        public string BndId { get; set; }
        public string RngId { get; set; }          
        public string CjcNo { get; set; }          
        public string SoSize { get; set; }
        public int Tpcs { get; set; }              

        public string Werks { get; set; }
        public string FloorId { get; set; }
        public string FloorName { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }

        // Renamed from SAP fields
        public string WorkOrder { get; set; }      // was Vbeln
        public string ErpNo { get; set; }          // was IhrezE
        public string PoNo { get; set; }           // was Bstkd
        public string CustomerName { get; set; }   // was Name1
        public string StyleCode { get; set; }      // was Pmatn
        public string StyleName { get; set; }      // was Maktx
        public string FabricColor { get; set; }    // was SoColName

        public string Status { get; set; }
        public string Usnam { get; set; }          // INDUCTION_DTL1.SCAN_BY

        public DateTime? InductionDate { get; set; }
        public TimeSpan? InductionTime { get; set; }
        public DateTime? OfflineDate { get; set; }
        public TimeSpan? OfflineTime { get; set; }

        public string StatusMessage { get; set; }
        public bool CanOffline { get; set; }
    }
}