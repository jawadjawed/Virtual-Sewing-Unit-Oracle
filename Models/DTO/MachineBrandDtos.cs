using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
   
    public record MachineBrandDto(
        int BrandId,
        string? BrandName,
        int MachineCount,
        DateTime? CreatedDate = null,
        DateTime? ModifiedDate = null);

    public record CreateMachineBrandDto(
        [Required, StringLength(100)] string BrandName);

    public record UpdateMachineBrandDto(
        int BrandId,
        [Required, StringLength(100)] string BrandName);

    public record MachineBrandFilterDto(
        string? SearchTerm = null,
        string? SortColumn = null,
        bool SortDesc = false,
        int Page = 1,
        int PageSize = 10);

    public class MachineBrandLookupDto
    {
        public int BrandId { get; set; }
        public string? BrandName { get; set; }
    }
}