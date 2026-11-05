namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation
{
    public class MachineAssignmentHistoryDto
    {
        //public int AssignmentId { get; set; }
        //public int OperationId { get; set; }
        //public string OperationName { get; set; } = string.Empty;
        //public int? MachineId { get; set; }
        //public string? MachineTagno { get; set; }
        //public string? MachineName { get; set; }
        //public int? LineId { get; set; }
        //public string? LineName { get; set; }
        //public int? ModelMasterId { get; set; }
        //public string? ModelCode { get; set; }
        //public string AssignmentType { get; set; } = string.Empty; // 'ASSIGNED' or 'RELEASED'
        //public DateTime? AssignedDt { get; set; }
        //public DateTime? ReleasedDt { get; set; }
        //public string? AssignedBy { get; set; }
        //public string? ReleasedBy { get; set; }
        //public string? Notes { get; set; }
        //public string? Duration { get; set; } // Formatted string like "2h 30m"
        //public double? DurationMinutes { get; set; }
        //public bool IsCurrent { get; set; }

        // ---- existing properties (unchanged) ----
        public int AssignmentId { get; set; }
        public int OperationId { get; set; }
        public int? MachineId { get; set; }
        public int? LineId { get; set; }
        public int? ModelMasterId { get; set; }
        public string? AssignmentType { get; set; }
        public DateTime? AssignedDt { get; set; }
        public DateTime? ReleasedDt { get; set; }
        public string? Notes { get; set; }
        public double? DurationMinutes { get; set; }
        public string? Duration { get; set; }
        public bool IsCurrent { get; set; }

      
        public string? OperationName { get; set; }
        public string? MachineTagno { get; set; }
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? LineName { get; set; }
        public string? ModelCode { get; set; }


    }

    public class MachineAssignmentHistoryFilterDto
    {
        public int? MachineId { get; set; }
        public int? OperationId { get; set; }

        
        public int? LineId { get; set; }

        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool? IsCurrent { get; set; }
        public string? SearchTerm { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;

    }


}
