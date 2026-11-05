using System.Reflection.Metadata;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    public record MachineTypeDto(int TypeId, string? TypeName, int MachineCount);
    public record CreateMachineTypeDto(string TypeName);
    public record UpdateMachineTypeDto(int TypeId, string TypeName);
    
    public record MachineTypeFilterDto(string? SearchTerm, string? SortColumn, bool SortDesc, int Page, int PageSize);
}
