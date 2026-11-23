namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.UnitLineMap
{
    public class UnitLineMapUnitDto
    {
        public string UnitId { get; set; } = "";
        public string UnitName { get; set; } = "";
        public string SupervisorId { get; set; } = "";
        public string SupervisorName { get; set; } = "";
        public int LineCount { get; set; }
    }

    public class UnitLineMapLineDto
    {
        public string LineId { get; set; } = "";
        public string LineName { get; set; } = "";
        public string FloorId { get; set; } = "";
        public string UnitId { get; set; } = "";     // "" = unassigned
        public string UnitName { get; set; } = "";
    }

    public class UnitLineMapEmployeeDto
    {
        public string EmpNo { get; set; } = "";
        public string EmpName { get; set; } = "";
        public string OprName { get; set; } = "";
        public string SkillSet { get; set; } = "";
        public string SkillSetDesc { get; set; } = "";
    }

    public class UnitLineMapSaveRequest
    {
        public string? UnitId { get; set; }          // null/empty = create
        public string UnitName { get; set; } = "";
        public string? SupervisorId { get; set; }
        public List<string> LineIds { get; set; } = new();
    }

    public class UnitLineMapResult<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public T? Data { get; set; }

        public static UnitLineMapResult<T> Ok(T? data, string message = "") =>
            new() { Success = true, Data = data, Message = message };
        public static UnitLineMapResult<T> Fail(string message) =>
            new() { Success = false, Message = message };
    }
}
