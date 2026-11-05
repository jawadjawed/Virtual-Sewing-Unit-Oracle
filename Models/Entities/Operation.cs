// Models/Entities/Operation.cs
namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class Operation
    {
        public int OperationId { get; set; }
        public int? MachineId { get; set; }
        public string OperationName { get; set; } = string.Empty;
        public decimal? OperationSam { get; set; }
        public decimal? OperationRate { get; set; }

        // Navigation property
        public Machine? Machine { get; set; }
    }
}