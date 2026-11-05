// Models/ApiResponse.cs
namespace Virtual_Sweing_Unit_Web_Based.Models
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
        public List<string> Errors { get; set; }
        public string ErrorCode { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public static ApiResponse<T> Ok(T data, string message = null) =>
            new() { Success = true, Data = data, Message = message };

        public static ApiResponse<T> Fail(string error, string code = null) =>
            new() { Success = false, Errors = new List<string> { error }, ErrorCode = code };
    }
}