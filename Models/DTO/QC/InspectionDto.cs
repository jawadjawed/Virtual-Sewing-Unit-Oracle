namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.QC
{
    public class InspectionDto
    {
        public string InspId { get; set; }
        public string BndId { get; set; }
        public int Tpcs { get; set; }
        public int ActualPcs { get; set; }
        public string LineId { get; set; }
        public List<PieceDto> Pieces { get; set; } = new();
    }

    public class PieceDto
    {
        public string InspieceId { get; set; } = string.Empty;
        public int PieceNo { get; set; }
        public string PieceDesc { get; set; } = string.Empty;
        public List<FaultAssignmentDto> Faults { get; set; } = new();
    }

    public class FaultAssignmentDto
    {
        public string FaultId { get; set; } = string.Empty;
        public string FaultName { get; set; } = string.Empty;
        public string OperationId { get; set; } = string.Empty;
        public string EmployeeId { get; set; }=string.Empty;
        public string InspieceId { get; internal set; } = string.Empty;
        public string Status { get; set; }
        public string OperationName { get; set; }
        public string EmployeeName { get; set; }
    }
}
