namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    public record MachineBrandDto(int BrandId, string? BrandName, int MachineCount);
    public record CreateMachineBrandDto(string BrandName);
    public record UpdateMachineBrandDto(int BrandId, string BrandName);
    public record MachineBrandFilterDto(string? SearchTerm, string? SortColumn, bool SortDesc, int Page, int PageSize);
}
