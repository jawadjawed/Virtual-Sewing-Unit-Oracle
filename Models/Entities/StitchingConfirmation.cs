namespace CMT_Offline_Testing.Models.Entities
{
    public class StitchingConfirmation
    {
        public long Id { get; set; }
        public string Vbeln { get; set; }
        public string Posnr { get; set; }
        public string BndId { get; set; }
        public string RngId { get; set; }
        public string IhrezE { get; set; }
        public string Bstkd { get; set; }
        public string Kunnr { get; set; }
        public string SoColId { get; set; }
        public string SoColName { get; set; }
        public string SizeId { get; set; }
        public string Matnr { get; set; }
        public string Mtart { get; set; }
        public string Matkl { get; set; }
        public string Aufnr { get; set; }
        public string CjcNo { get; set; }
        public int Tpcs { get; set; }
        public string Usnam { get; set; }
        public DateTime CpuDt { get; set; }
        public TimeSpan CpuTm { get; set; }
        public string Rueck { get; set; }
        public string Rmzhl { get; set; }
    }
}
