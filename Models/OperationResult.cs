// Models/OperationResult.cs
namespace CMT_Offline_Testing.Models
{
    public class OperationResult
    {

        public bool Success { get; set; }
        public string Message { get; set; }

        public static OperationResult Successful(string message) =>
            new() { Success = true, Message = message };

        public static OperationResult Failed(string message) =>
            new() { Success = false, Message = message };
    }
}