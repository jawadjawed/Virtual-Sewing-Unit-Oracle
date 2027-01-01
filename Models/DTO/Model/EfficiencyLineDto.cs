//namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
//{
//    public class EfficiencyLineDto
//    {
//        public int LineId { get; set; }
//        public string LineName { get; set; }
//        public string ModelName { get; set; }
//        public decimal Target { get; set; }
//        public List<HourlyEfficiencyDto> Hours { get; set; } = new();
//        public decimal DailyEfficiency { get; set; }
//        public decimal TotalInductionInline { get; set; }
//        public decimal TotalOfflinePieces { get; set; }
//        public List<string> ModelNames { get; set; } = new();
//        public int AvailableInduction { get; set; }       
//        public int CutPapers { get; set; }                
//        public int TotalCutPaperPieces { get; set; }      
//        public decimal TotalInlineOffline { get; set; }  
//        public decimal BalOffline { get; set; }           
//    }

//    public class HourlyEfficiencyDto
//    {
//        public int Hour { get; set; }          // 9, 10, ... 17
//        public int Pieces { get; set; }        // sum of TPCS - REJPCS in that hour
//        public decimal Efficiency { get; set; } // (Pieces / hourly target) * 100
//    }
//}


namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class EfficiencyLineDto
    {
        public int LineId { get; set; }
        public string LineName { get; set; }
        public string ModelName { get; set; }
        public decimal Target { get; set; }
        public List<HourlyEfficiencyDto> Hours { get; set; } = new();
        public decimal DailyEfficiency { get; set; }
        public decimal TotalInductionInline { get; set; }
        public decimal TotalOfflinePieces { get; set; }
        public List<string> ModelNames { get; set; } = new();
        public int AvailableInduction { get; set; }
        public int CutPapers { get; set; }
        public int TotalCutPaperPieces { get; set; }
        public decimal TotalInlineOffline { get; set; }
        public decimal BalOffline { get; set; }
        public decimal TotalInductedPieces { get; set; }
        public int TotalWipOffline { get; set; }
    }

    public class HourlyEfficiencyDto
    {
        public int Hour { get; set; }          // 9, 10, ... 17
        public int Pieces { get; set; }        // sum of TPCS - REJPCS in that hour
        public decimal Efficiency { get; set; } // (Pieces / hourly target) * 100
        public int InductedPieces { get; set; }
    }
}