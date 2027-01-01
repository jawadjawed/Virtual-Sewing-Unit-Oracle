//namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports
//{
//    public class InductionReportRow
//    {
//        public DateTime? Date { get; set; }
//        public string CustomerName { get; set; } = "";
//        public string PoNo { get; set; } = "";
//        public string Style { get; set; } = "";
//        public string GarmentDescription { get; set; } = "";
//        public string FabricColor { get; set; } = "";

//        // size label -> pieces (columns are dynamic)
//        public Dictionary<string, int> Sizes { get; set; } = new();

//        public int InductionIn { get; set; }
//        public int InductionOut { get; set; }
//        public int Wip { get; set; }
//        public string LineName { get; set; } = "";
//    }

//    public class InductionReportResponse
//    {
//        public List<string> Sizes { get; set; } = new();          // ordered S, M, L, XL, 2XL ...
//        public List<InductionReportRow> Rows { get; set; } = new();
//        public Dictionary<string, int> SizeTotals { get; set; } = new();
//        public int TotalIn { get; set; }
//        public int TotalOut { get; set; }
//        public int TotalWip { get; set; }
//    }

//    public class InductionReportFilter
//    {
//        public string FromDate { get; set; } = "";   // yyyyMMdd
//        public string ToDate { get; set; } = "";     // yyyyMMdd
//        public string? Customer { get; set; }
//        public string? Style { get; set; }
//        public string? PoNo { get; set; }
//        public string? WorkOrder { get; set; }
//        public string? Line { get; set; }
//        public bool GroupByLine { get; set; } = true;
//    }
//    public class InductionFilterOptions
//    {
//        public List<string> Customers { get; set; } = new();
//        public List<string> Styles { get; set; } = new();
//        public List<string> Pos { get; set; } = new();
//        public List<string> WorkOrders { get; set; } = new();
//        public List<string> Lines { get; set; } = new();
//    }
//}




namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports
{
    public class InductionReportRow
    {
        public DateTime? Date { get; set; }
        public string CustomerName { get; set; } = "";
        public string PoNo { get; set; } = "";
        public string Style { get; set; } = "";
        public string GarmentDescription { get; set; } = "";
        public string FabricColor { get; set; } = "";

        public Dictionary<string, int> OutSizes { get; set; } = new();

        // size label -> pieces (columns are dynamic)
        public Dictionary<string, int> Sizes { get; set; } = new();

        public int InductionIn { get; set; }
        public int InductionOut { get; set; }
        public int Wip { get; set; }
        public string LineName { get; set; } = "";
    }

    public class InductionReportResponse
    {
        public List<string> Sizes { get; set; } = new();          // ordered S, M, L, XL, 2XL ...
        public List<InductionReportRow> Rows { get; set; } = new();
        public Dictionary<string, int> SizeTotals { get; set; } = new();
        public int TotalIn { get; set; }
        public int TotalOut { get; set; }
        public int TotalWip { get; set; }

        public Dictionary<string, int> OutSizeTotals { get; set; } = new();
    }

    public class InductionReportFilter
    {
        public string FromDate { get; set; } = "";   // yyyyMMdd
        public string ToDate { get; set; } = "";     // yyyyMMdd
        public List<string>? Customer { get; set; }
        public List<string>? Style { get; set; }
        public List<string>? PoNo { get; set; }
        public List<string>? WorkOrder { get; set; }
        //public string? Line { get; set; }
        public List<string>? Line { get; set; }
        public List<string> FabricColor { get; set; } = new();
        public bool GroupByLine { get; set; } = true;
    }
    public class InductionFilterOptions
    {
        public List<string> Customers { get; set; } = new();
        public List<string> Styles { get; set; } = new();
        public List<string> Pos { get; set; } = new();
        public List<string> WorkOrders { get; set; } = new();
        public List<string> Lines { get; set; } = new();
        public List<string> FabricColors { get; set; } = new();

    }
}