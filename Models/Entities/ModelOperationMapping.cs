namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class ModelOperationMapping
    {
        private string _mapId;
        public string MapId
        {
            get => _mapId;
            set => _mapId = value ?? string.Empty; // ✅ Don't throw here - validate at business layer
        }
        public string ModelMasterId { get; set; } = string.Empty;
        public string OperationId { get; set; } = string.Empty;
        public string SequenceOrder { get; set; } = string.Empty; // Stored as NVARCHAR
        public string ? IsActive { get; set; }
        public string? CreatedDate { get; set; }
        public string? ModifiedDate { get; set; }
        public decimal? OperationRate { get; set; } // DECIMAL in schema, keep as decimal

        // Denormalized fields for DTO-like queries (optional)
        public string? ModelCode { get; set; }
        public string? ModelName { get; set; }
        public string? OperationName { get; set; }
        public decimal? OperationSam { get; set; }
        public string? MachineName { get; set; }
    }
}