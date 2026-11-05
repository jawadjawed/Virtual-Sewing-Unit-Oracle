namespace CMT_Offline_Testing.Models.DTOs
{
    public class BundleInfoDto
    {
        public long CmtId { get; set; }
        public string BndId { get; set; }
        public string FloorId { get; set; }
        public string FloorName { get; set; }
        public string Werks { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }
        public string CjcNo { get; set; }
        public string SoSize { get; set; }
        public int Tpcs { get; set; }
        public string Pmatn { get; set; }
        public string Maktx { get; set; }
        public string Vbeln { get; set; }
        public string SoColId { get; set; }
        public string SoColName { get; set; }
        public string Bstkd { get; set; }
        public string IhrezE { get; set; }
        public string Name1 { get; set; }
        public string Name4 { get; set; }
        public string Status { get; set; }
        public DateTime? InductionDate { get; set; }
        public DateTime? OfflineDate { get; set; }

        // Times use TimeSpan? (NOT DateTime?)
        public TimeSpan? InductionTime { get; set; }
        public TimeSpan? OfflineTime { get; set; }

        public string StatusMessage { get; set; }
        public bool CanOffline { get; set; }
        // MISSING PROPERTIES - ADD THESE
        public string RngId { get; set; }
        public string Usnam { get; set; }
    }
}
