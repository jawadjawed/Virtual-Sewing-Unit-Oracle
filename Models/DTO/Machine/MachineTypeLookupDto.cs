using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine
{
    public record MachineTypeDto(int TypeId, string? TypeName, string? Abrv, int MachineCount);

    public record CreateMachineTypeDto(
        [Required, StringLength(100)] string TypeName,
        [Required, StringLength(10)] string Abrv);

    public record UpdateMachineTypeDto(
        int TypeId,
        [Required, StringLength(100)] string TypeName,
        [Required, StringLength(10)] string Abrv);

    public class MachineTypeLookupDto
    {
        public int TypeId { get; set; }
        public string? TypeName { get; set; }
        public string? Abrv { get; set; }
    }

    public record MachineTypeFilterDto(
    string? SearchTerm = null,
    string? SortColumn = null,
    bool SortDesc = false,
    int Page = 1,
    int PageSize = 100);
}
