
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

//namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
//{
//    public interface IInductionReportRepository
//    {
//        Task<List<InductionReportRaw>> GetInductionReportAsync(InductionReportFilter f);
//        Task<List<InductionFilterRaw>> GetFilterCombosAsync(string fromDate, string toDate);
//    }
//    public class InductionReportRaw
//    {
//        public string InDate { get; set; } = "";        // yyyyMMdd
//        public string LineName { get; set; } = "";      // NEW
//        public string CustomerName { get; set; } = "";
//        public string PoNo { get; set; } = "";
//        public string Style { get; set; } = "";
//        public string GarmentDescription { get; set; } = "";
//        public string FabricColor { get; set; } = "";
//        public string Size { get; set; } = "";
//        public int InPieces { get; set; }
//        public int OutPieces { get; set; }
//    }

//    public class InductionFilterRaw
//    {
//        public string LineName { get; set; } = "";      // NEW
//        public string CustomerName { get; set; } = "";
//        public string PoNo { get; set; } = "";
//        public string Style { get; set; } = "";
//        public string WorkOrder { get; set; } = "";
//    }
//}







using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public interface IInductionReportRepository
    {
        Task<List<InductionReportRaw>> GetInductionReportAsync(InductionReportFilter f);
        Task<List<InductionFilterRaw>> GetFilterCombosAsync(string fromDate, string toDate);
    }
    public class InductionReportRaw
    {
        public string InDate { get; set; } = "";        // yyyyMMdd
        public string LineName { get; set; } = "";      // NEW
        public string CustomerName { get; set; } = "";
        public string PoNo { get; set; } = "";
        public string Style { get; set; } = "";
        public string GarmentDescription { get; set; } = "";
        public string FabricColor { get; set; } = "";
        public string Size { get; set; } = "";
        public int InPieces { get; set; }
        public int OutPieces { get; set; }
    }

    public class InductionFilterRaw
    {
        public string LineName { get; set; } = "";      // NEW
        public string CustomerName { get; set; } = "";
        public string PoNo { get; set; } = "";
        public string Style { get; set; } = "";
        public string WorkOrder { get; set; } = "";
        public string FabricColor { get; set; } = "";


    }
}




