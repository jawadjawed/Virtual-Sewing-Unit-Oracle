namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class LineModelAssignment
    {
        public string AssignmentId { get; set; }   // assignment_id
        public string ModelMasterId { get; set; }
        public string LineId { get; set; }
        public string LineName { get; set; }   // joined from ZPP_VS_LINE
        public string ModelCode { get; set; }   // joined from zpp_vs_model
        public string ModelName { get; set; }   // joined from zpp_vs_model
        public decimal? StartDate { get; set; }   // DECIMAL(8)  YYYYMMDD
        public decimal? EndDate { get; set; }
        public string IsActive { get; set; }   // '1' / '0'
        public string EndReason { get; set; }
        public decimal? CreatedDate { get; set; }   // DECIMAL(14) YYYYMMDDHHmmss
        public decimal? ModifiedDate { get; set; }
    }
}
