// Models/DTO/Machine/MachineFilterDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine
{
    public class MachineFilterDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SearchTerm { get; set; }
        public string? MachineCategory { get; set; }
        public int? TypeId { get; set; }
        public int? BrandId { get; set; }
        public int? LineId { get; set; }
        public bool? IsActive { get; set; }
    }
}