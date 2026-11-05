// Models/DTO/Model/ModelDto.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Model
{
    public class ModelDto
    {
        public int ModelId { get; set; }
        public string ModelDescription { get; set; }
        public int LineId { get; set; }
        public string LineName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public string Status => IsActive ? "Active" : "Inactive";
        public string Duration => EndDate.HasValue
            ? $"{(EndDate.Value - StartDate).TotalDays:F0} days"
            : $"{(DateTime.Now - StartDate).TotalDays:F0} days (ongoing)";
    }

    public class CreateModelDto
    {
        public string ModelDescription { get; set; }
        public int LineId { get; set; }
    }

    public class UpdateModelDto
    {
        public int ModelId { get; set; }
        public string ModelDescription { get; set; }
        public int LineId { get; set; }
    }

    public class ChangeModelDto
    {
        public int CurrentModelId { get; set; }
        public string NewModelDescription { get; set; }
        public int LineId { get; set; }
    }

    public class ModelHistoryDto
    {
        public int LineId { get; set; }
        public string LineName { get; set; }
        public List<ModelDto> Models { get; set; }
    }
}