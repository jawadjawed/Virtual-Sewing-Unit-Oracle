using Virtual_Sweing_Unit_Web_Based.Models.Tally;

namespace Virtual_Sweing_Unit_Web_Based.ViewModels
{
    //public class CutPaperIndexViewModel
    //{
    //    public List<LineOption> Lines { get; set; } = new();
    //    public List<CutPaperCardDto> Cards { get; set; } = new();
    //}
    public class CutPaperIndexViewModel
    {
        public List<LineOption> Lines { get; set; } = new();
        public List<CutPaperCardDto> Cards { get; set; } = new();

        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        public string? FilterLineId { get; set; }
        public string? FilterSearch { get; set; }
        public DateTime? FilterDateFrom { get; set; }
        public DateTime? FilterDateTo { get; set; }
        public string? FilterStyle { get; set; }
        public string? FilterPoNo { get; set; }
     

    }
    public class LineOption
    {
        public string LineId { get; set; }
        public string LineName { get; set; }
    }
}