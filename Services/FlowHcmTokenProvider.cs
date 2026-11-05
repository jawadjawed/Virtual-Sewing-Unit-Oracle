using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.FlowHcm;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.FlowHcm_option;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IFlowHcmTokenProvider
    {
        Task<string> GetTokenAsync(CancellationToken ct = default);
        void InvalidateToken();
    }

    public class FlowHcmTokenProvider : IFlowHcmTokenProvider
    {
        private const string CacheKey = "flowhcm:token";
        private readonly IHttpClientFactory _httpFactory;
        private readonly IMemoryCache _cache;
        private readonly FlowHcmOptions _options;
        private readonly ILogger<FlowHcmTokenProvider> _logger;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public FlowHcmTokenProvider(
            IHttpClientFactory httpFactory,
            IMemoryCache cache,
            IOptions<FlowHcmOptions> options,
            ILogger<FlowHcmTokenProvider> logger)
        {
            _httpFactory = httpFactory;
            _cache = cache;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<string> GetTokenAsync(CancellationToken ct = default)
        {
            if (_cache.TryGetValue(CacheKey, out string cachedToken))
                return cachedToken;

            await _lock.WaitAsync(ct);
            try
            {
                // Double-check after acquiring the lock
                if (_cache.TryGetValue(CacheKey, out cachedToken))
                    return cachedToken;

                var client = _httpFactory.CreateClient("FlowHcmClient");
                var payload = new FlowHcmAuthRequest
                {
                    Email = _options.Email,
                    Password = _options.Password,
                    Token = _options.IntegrationToken
                };
                var response = await client.PostAsJsonAsync("IntegrationLogin", payload, ct);
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<FlowHcmAuthResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    ct);

                var token = result?.Informations?.FirstOrDefault()?.MyToken;

                if (string.IsNullOrWhiteSpace(token))
                {
                    _logger.LogWarning("FlowHCM login response missing token. Code={Code}, Message={Message}",
                        result?.Code, result?.Message);
                    throw new InvalidOperationException("FlowHCM login succeeded but no token was returned.");
                }

                _cache.Set(CacheKey, token, TimeSpan.FromMinutes(_options.TokenCacheMinutes));
                return token;


                //var response = await client.postasjsonasync("integrationlogin", payload, ct);
                //response.ensuresuccessstatuscode();


                //var result = await response.content.readfromjsonasync<flowhcmauthresponse>(cancellationtoken: ct);
                //if (string.isnullorwhitespace(result?.mytoken))
                //    throw new invalidoperationexception("flowhcm login succeeded but no token was returned.");

                //_cache.set(cachekey, result.mytoken, timespan.fromminutes(_options.tokencacheminutes));
                //return result.mytoken;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to acquire FlowHCM token");
                throw;
            }
            finally
            {
                _lock.Release();
            }
        }

        public void InvalidateToken() => _cache.Remove(CacheKey);
    }
}