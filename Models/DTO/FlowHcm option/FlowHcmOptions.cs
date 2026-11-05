namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.FlowHcm_option
{
    public class FlowHcmOptions
    {
        public string BaseUrl { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string IntegrationToken { get; set; }
        public int TokenCacheMinutes { get; set; } = 25;
        public int ImageCacheHours { get; set; } = 12;
    }
}
