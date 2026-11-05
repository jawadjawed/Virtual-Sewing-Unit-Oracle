namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.BundleMovement
{
    public class BundleMovementDTO
    {
        public string BmId { get; set; } = string.Empty;
        public string Bndid { get; set; } = string.Empty;
        public int Tpcs { get; set; } = 0;
        public int? ActualPcs { get; set; } = 0;
        public string Remarks { get; set; } = string.Empty;
        public string ProcessId { get; set; } = string.Empty;
        public string ProcessName { get; set; } = string.Empty;

        public DateTime? Cpudt { get; set; }
        public DateTime? Cputm { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Status => ActualPcs.HasValue ? "Completed" : "In Process";
    }


    public class ScanInRequestDTO
    {
        public string Bndid { get; set; } = string.Empty;
        public int Tpcs { get; set; } = 0;
        public string ProcessId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;


    }

    public class ScanInResultDTO
    {
        public string Bndid { get; set; }
        public string BmId { get; set; }
        public int Tpcs { get; set; } = 0;
        public string ProcessId { get; set; } = string.Empty;
        public DateTime CpudDt { get; set; }

    }
    public class ScanOutCheckRequestDto
    {
        public string Bndid { get; set; } = string.Empty;
        public string ProcessId { get; set; } = string.Empty;
    }
    public class ScanOutPromptDto
    {
        public string BmId { get; set; } = string.Empty;
        public string Bndid { get; set; } = string.Empty;
        public string ProcessId { get; set; } = string.Empty;

        /// <summary>Total pieces captured at scan-in (read-only reference).</summary>
        public int Tpcs { get; set; }

        /// <summary>Defaults to Tpcs. Editable by the user before Save.</summary>
        public int ActualPcs { get; set; }

        public string? Remarks { get; set; }
    }
    public class ScanOutRequestDto
    {
        public string BmId { get; set; } = string.Empty;
        public int ActualPcs { get; set; }
        public string? Remarks { get; set; }
        public string Username { get; set; } = string.Empty;
    }
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }

        public static ApiResponse<T> Ok(T data, string? message = null) =>
            new() { Success = true, Data = data, Message = message };

        public static ApiResponse<T> Fail(string message) =>
            new() { Success = false, Message = message };
    }

}
