namespace CMT_Offline_Testing.Models.Entities
{
    public class CjcBundle
    {
        public string BndId { get; set; }
        public string RngId { get; set; }
        public string RollNo { get; set; }
        public string CjcNo { get; set; }
        public string SoSize { get; set; }
        public int Tpcs { get; set; }
        public int RejPcs { get; set; }

        public int Pieces => Tpcs - RejPcs;
    }
}
