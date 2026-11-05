namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
{
    public class OperationFilterDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SearchTerm { get; set; }
        public int? MachineId { get; set; }
        public decimal? MinSam { get; set; }
        public decimal? MaxSam { get; set; }
        public int? ModelMasterId { get; set; }
        public int? LineId { get; set; }
    }
}
