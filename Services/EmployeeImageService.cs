using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.FlowHcm;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.FlowHcm_option;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IEmployeeImageService
    {
        Task<byte[]?> GetEmployeeImageBytesAsync(string employeeCode, CancellationToken ct = default);
    }

    public class EmployeeImageService : IEmployeeImageService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IFlowHcmTokenProvider _tokenProvider;
        private readonly IMemoryCache _cache;
        private readonly FlowHcmOptions _options;
        private readonly ILogger<EmployeeImageService> _logger;

        public EmployeeImageService(
            IHttpClientFactory httpFactory,
            IFlowHcmTokenProvider tokenProvider,
            IMemoryCache cache,
            IOptions<FlowHcmOptions> options,
            ILogger<EmployeeImageService> logger)
        {
            _httpFactory = httpFactory;
            _tokenProvider = tokenProvider;
            _cache = cache;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<byte[]?> GetEmployeeImageBytesAsync(string employeeCode, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(employeeCode))
                return null;

            var cacheKey = $"flowhcm:image:{employeeCode}";
            if (_cache.TryGetValue(cacheKey, out byte[]? cached))
                return cached;

            var bytes = await FetchImageAsync(employeeCode, retryOn401: true, ct);

            if (bytes != null)
            {
                _cache.Set(cacheKey, bytes, TimeSpan.FromHours(_options.ImageCacheHours));
            }
            else
            {
                // Cache the "no image" result briefly too, so a bad/missing employee code
                // doesn't get hammered every render cycle.
                _cache.Set(cacheKey, (byte[]?)null, TimeSpan.FromMinutes(5));
            }

            return bytes;
        }

        //private async Task<byte[]?> FetchImageAsync(string employeeCode, bool retryOn401, CancellationToken ct)
        //{
        //    try
        //    {
        //        var token = await _tokenProvider.GetTokenAsync(ct);
        //        var client = _httpFactory.CreateClient("FlowHcmClient");

        //        var request = new HttpRequestMessage(HttpMethod.Post, "GetEmployeeImage")
        //        {
        //            Content = JsonContent.Create(new FlowHcmEmployeeImageRequest
        //            {
        //                Email = _options.Email,
        //                Password = _options.Password,
        //                Token = _options.IntegrationToken,
        //                EmployeeCode = employeeCode
        //            })
        //        };
        //        request.Headers.Add("Token", token);

        //        var response = await client.SendAsync(request, ct);

        //        if (response.StatusCode == HttpStatusCode.Unauthorized && retryOn401)
        //        {
        //            _tokenProvider.InvalidateToken();
        //            return await FetchImageAsync(employeeCode, retryOn401: false, ct);
        //        }

        //        if (!response.IsSuccessStatusCode)
        //        {
        //            _logger.LogWarning("FlowHCM image fetch failed for {EmployeeCode}: {StatusCode}",
        //                employeeCode, response.StatusCode);
        //            return null;
        //        }

        //        var result = await response.Content.ReadFromJsonAsync<FlowHcmEmployeeImageResponse>(cancellationToken: ct);
        //        var base64 = result?.EmployeeImageRequest?
        //            .SelectMany(x => x)
        //            .Select(i => i.ImageURL)
        //            .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));

        //        if (string.IsNullOrWhiteSpace(base64))
        //            return null;

        //        // Strip a data URI prefix if FlowHCM ever includes one (data:image/jpeg;base64,....)
        //        var commaIndex = base64.IndexOf(',');
        //        if (base64.StartsWith("data:") && commaIndex > -1)
        //            base64 = base64[(commaIndex + 1)..];

        //        return Convert.FromBase64String(base64);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error fetching employee image for {EmployeeCode}", employeeCode);
        //        return null;
        //    }
        //}


        private async Task<byte[]?> FetchImageAsync(string employeeCode, bool retryOn401, CancellationToken ct)
        {
            try
            {
                var token = await _tokenProvider.GetTokenAsync(ct);
                _logger.LogInformation("FlowHCM token acquired: {TokenPrefix}...", token?.Substring(0, Math.Min(8, token.Length)));

                var client = _httpFactory.CreateClient("FlowHcmClient");

                var request = new HttpRequestMessage(HttpMethod.Post, "GetEmployeeImage")
                {
                    Content = JsonContent.Create(new FlowHcmEmployeeImageRequest
                    {
                        Email = _options.Email,
                        Password = _options.Password,
                        Token = _options.IntegrationToken,
                        EmployeeCode = employeeCode
                    })
                };
                request.Headers.Add("Token", token);

                var response = await client.SendAsync(request, ct);
                var rawBody = await response.Content.ReadAsStringAsync(ct);

                _logger.LogInformation("FlowHCM image response for {EmployeeCode}: Status={Status}, Body={Body}",
                    employeeCode, response.StatusCode, rawBody.Length > 500 ? rawBody[..500] + "...(truncated)" : rawBody);

                if (response.StatusCode == HttpStatusCode.Unauthorized && retryOn401)
                {
                    _tokenProvider.InvalidateToken();
                    return await FetchImageAsync(employeeCode, retryOn401: false, ct);
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("FlowHCM image fetch failed for {EmployeeCode}: {StatusCode}", employeeCode, response.StatusCode);
                    return null;
                }

                var result = System.Text.Json.JsonSerializer.Deserialize<FlowHcmEmployeeImageResponse>(rawBody,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var base64 = result?.EmployeeImageRequest?
                    .Where(x => x != null)
                    .SelectMany(x => x)
                    .Where(i => i != null)
                    .Select(i => i.ImageURL)
                    .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));

                _logger.LogInformation("FlowHCM base64 extracted for {EmployeeCode}: {HasValue} (length {Length})",
                    employeeCode, base64 != null, base64?.Length ?? 0);

                if (string.IsNullOrWhiteSpace(base64))
                    return null;

                var commaIndex = base64.IndexOf(',');
                if (base64.StartsWith("data:") && commaIndex > -1)
                    base64 = base64[(commaIndex + 1)..];

                return Convert.FromBase64String(base64);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching employee image for {EmployeeCode}", employeeCode);
                return null;
            }
        }
    }
}