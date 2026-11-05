using System.Text.Json.Serialization;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.FlowHcm
{
    public class FlowHcmAuthRequest
    {
        [JsonPropertyName("email")] public string Email { get; set; }
        [JsonPropertyName("password")] public string Password { get; set; }
        [JsonPropertyName("Token")] public string Token { get; set; }
    }

    public class FlowHcmAuthResponse
    {
        [JsonPropertyName("code")] public int Code { get; set; }
        [JsonPropertyName("message")] public string Message { get; set; }
        [JsonPropertyName("informations")] public List<FlowHcmAuthInformation> Informations { get; set; }
    }
    public class FlowHcmAuthInformation
    {
        [JsonPropertyName("message")] public string Message { get; set; }
        [JsonPropertyName("myToken")] public string MyToken { get; set; }
    }
    public class FlowHcmEmployeeImageRequest
    {
        [JsonPropertyName("email")] public string Email { get; set; }
        [JsonPropertyName("password")] public string Password { get; set; }
        [JsonPropertyName("Token")] public string Token { get; set; }
        [JsonPropertyName("employeeCode")] public string EmployeeCode { get; set; }
    }

    public class FlowHcmEmployeeImageResponse
    {
        [JsonPropertyName("employeeImageRequest")]
        public List<List<FlowHcmEmployeeImageItem>> EmployeeImageRequest { get; set; }
    }

    public class FlowHcmEmployeeImageItem
    {
        [JsonPropertyName("ImageURL")] public string ImageURL { get; set; }
    }
}