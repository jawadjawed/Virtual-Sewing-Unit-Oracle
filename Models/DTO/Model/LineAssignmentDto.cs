namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class LineAssignmentDto
    {
        public int AssignmentId { get; set; }
        public int LineId { get; set; }
        public string LineName { get; set; }
        public int ModelMasterId { get; set; }
        public string ModelCode { get; set; }
        public string ModelName { get; set; }
        public bool IsActive { get; set; }
        public string EndReason { get; set; }
        public decimal? StartedAt { get; set; }
    }
}
