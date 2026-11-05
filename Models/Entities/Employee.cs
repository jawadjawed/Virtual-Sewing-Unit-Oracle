namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class Employee
    {
        public string EmpId { get; set; } = null!;
        public string EmpName { get; set; } = null!;
        public string? EmpDesignation { get; set; }
        public string? EmpDept { get; set; }
        public string? EmpStatus { get; set; }
        public string? EmpStatus1 { get; set; }
        public DateTime? EmpDoj { get; set; }
        public string? EmpStation { get; set; }
        public string? EmpReportingto { get; set; }
        public string? EmpCellno { get; set; }
        public string? EmpGroup { get; set; }
        public string? EmpProvince { get; set; }
        public string? EmpArea { get; set; }
        public string? EmpSubdept { get; set; }
        public string? EmpVendor { get; set; }
        public string? EmpGendre { get; set; }
    }
}
