namespace CMT_Offline_Testing.Models.Entities
{
    public class CjcDetail
    {
        public string Cyy { get; set; }
        public string Cmm { get; set; }
        public string JobCard { get; set; }
        public string CjcNo => $"{Cyy}-{Cmm}-{JobCard}";
        public string Pmatn { get; set; }
        public string Vbeln { get; set; }
        public string SoColId { get; set; }
        public string BatchId { get; set; }

        public ColorList Color { get; set; }
    }
}
