// Models/Entities/Model.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class Model
    {
        public int ModelId { get; set; }
        public string ModelDescription { get; set; }
        public int LineId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        // Navigation
        public Line Line { get; set; }
    }
}