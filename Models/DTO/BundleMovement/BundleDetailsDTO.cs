namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.BundleMovement
{
    public class BundleDetailsDTO
    {
        public string Bndid { get; set; } = string.Empty;
        public string Cjcno { get; set; } = string.Empty;
        public string Bndno { get; set; } = string.Empty;
        public string Rngid { get; set; } = string.Empty;
        public int Rollno { get; set; }
        public string Sosize { get; set; } = string.Empty;
        public int Tpcs { get; set; }
        public int RejPcs { get; set; }
        public int BalPcs { get; set; }
        public string Usnam { get; set; } = string.Empty;
        public DateTime? Cpudt { get; set; }
        public TimeSpan? Cputm { get; set; }

        public BundleJobCardInfoDTO? JobCard { get; set; }
    }

    public class BundleJobCardInfoDTO
    {
        public string? Style { get; set; }
        public string? SoNumber { get; set; }
        public string? Workorder { get; set; }
        public string? ComboColor { get; set; }
        public string? FabricColor { get; set; }
    }
}