namespace CMT_Offline_Testing.Models.DTOs
{
    public class MprDetailDto
    {
        public string Vbeln { get; set; }
        public string Posnr { get; set; }
        public string SoMatnr { get; set; }
        public string Pmatnr { get; set; }
        public string Pmtart { get; set; }
        public string Matnr { get; set; }
        public string Mtart { get; set; }
        public string Matkl { get; set; }
        public string GrreqRaw { get; set; }
        //public decimal Grreq { get; set; }
        public decimal Grreq => decimal.TryParse(GrreqRaw, out var d) ? d : 0;
        public string Prdha { get; set; }
        public string Extwg { get; set; }
        public string FshMgAt1 { get; set; }
        public string FshMgAt2 { get; set; }
        public string FshMgAt3 { get; set; }
        public string Maktx { get; set; }
        public string Mtbez { get; set; }
        public string Wgbez { get; set; }
        public string Aufnr { get; set; }
    }
}
