namespace CMT_Offline_Testing.Models.Entities
{
    public class CmtOffline
    {
        public long Id { get; set; }
        public long CmtId { get; set; }
        public string ObdId { get; set; }
        public string EmpNo { get; set; }
        public string Usnam { get; set; }
        public DateTime CpuDt { get; set; }
        public TimeSpan CpuTm { get; set; }
    }
}
