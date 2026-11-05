namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class ModelMaster
    {
        //public string ModelMasterId { get; set; } = string.Empty;  // ← string for SAP HANA NVARCHAR
        //public string ModelCode { get; set; } = string.Empty;
        //public string ModelName { get; set; } = string.Empty;
        //public string? ModelDescription { get; set; }
        //public string? Category { get; set; }
        //public DateTime CreatedDate { get; set; }
        //public DateTime? ModifiedDate { get; set; }
        //public bool IsActive { get; set; } = true;

        //// Navigation (optional for Dapper)
        //public ICollection<ModelOperationMapping>? Operations { get; set; }
        public string ModelMasterId { get; set; } = string.Empty;
        public string ModelCode { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public string? ModelDescription { get; set; }
        public string? Category { get; set; }

        // ✅ FIXED (string instead of DateTime)
        public string CreatedDate { get; set; } = string.Empty;
        public string? ModifiedDate { get; set; }
        public string? Target {  get; set; }

        // ✅ FIXED (string instead of bool)
        public string IsActive { get; set; } = "1";

        public ICollection<ModelOperationMapping>? Operations { get; set; }
    }
}