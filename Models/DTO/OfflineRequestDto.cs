namespace CMT_Offline_Testing.Models.DTOs
{
    public class OfflineRequestDto
    {
        public long CmtId { get; set; }
        public string BndId { get; set; }
        public DateTime OfflineDate { get; set; }
        public TimeSpan OfflineTime { get; set; }
        public bool AutoTagPrevious { get; set; }
    }
}
