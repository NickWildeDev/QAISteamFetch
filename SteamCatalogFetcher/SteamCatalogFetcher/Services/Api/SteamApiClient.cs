using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Polly;
using SteamCatalogFetcher.Models;
using System.Text.Json;

namespace SteamCatalogFetcher.Services.Api
{
    public class SteamApiClient : ISteamApiClient
    {
        private readonly ILogger<SteamApiClient> _logger;
        private readonly HttpClient _httpClient;
        private readonly SteamApiConfig _config;

        public SteamApiClient(HttpClient httpClient, ILogger<SteamApiClient> logger, IOptions<SteamApiConfig> config)
        {
            _httpClient = httpClient;
            _logger = logger;
            _config = config.Value;
            
            _httpClient.BaseAddress = new Uri(_config.BaseUrl);
            _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);
        }

        public async Task<List<SteamAppBasic>?> GetAppListAsync(CancellationToken cancellationToken)
        {
            var url = $"{_config.BaseUrl}/ISteamApps/GetAppList/v2/";
            
            try
            {
                _logger.LogInformation("Fetching Steam app list from {url}", url);
                
                var response = await _httpClient.GetAsync(url, cancellationToken);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Failed to fetch app list. Status: {statusCode}", response.StatusCode);
                    return null;
                }
                
                var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                
                var appListResponse = System.Text.Json.JsonSerializer.Deserialize<SteamAppListResponse>(jsonContent, options);
                
                if (appListResponse?.AppList?.Apps == null)
                {
                    _logger.LogWarning("App list response is null or contains no apps");
                    return null;
                }
                
                _logger.LogInformation("Successfully fetched {count} apps from Steam", appListResponse.AppList.Apps.Count);
                return appListResponse.AppList.Apps;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching Steam app list");
                return null;
            }
        }

        public async Task<SteamAppDetail?> GetAppDetailsAsync(int appId, string language, CancellationToken cancellationToken)
        {
            var url = $"{_config.StoreBaseUrl}/api/appdetails?appids={appId}&l={language}";
            
            try
            {
                _logger.LogDebug("Fetching app details for app {appId} in language {language}", appId, language);
                
                // Apply request delay to be respectful to the API
                if (_config.RequestDelayMs > 0)
                {
                    await Task.Delay(_config.RequestDelayMs, cancellationToken);
                }
                
                var response = await _httpClient.GetAsync(url, cancellationToken);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Failed to fetch details for app {appId} in language {language}. Status: {statusCode}", 
                        appId, language, response.StatusCode);
                    return null;
                }
                
                var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                
                // Steam API returns a dictionary with appid as key
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                
                try
                {
                    var responseObject = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, SteamAppDetailsResponse>>(jsonContent, options);
                    
                    if (responseObject?.TryGetValue(appId.ToString(), out var appDetailsResponse) == true && 
                        appDetailsResponse.Success && 
                        appDetailsResponse.Data != null)
                    {
                        _logger.LogDebug("Successfully fetched details for app {appId} in language {language}", appId, language);
                        return appDetailsResponse.Data;
                    }
                    else
                    {
                        _logger.LogWarning("App {appId} not found or unavailable in language {language}", appId, language);
                        return null;
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error parsing JSON response for app {appId} in language {language}: {content}", 
                        appId, language, jsonContent.Substring(0, Math.Min(500, jsonContent.Length)));
                    return null;
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogDebug("Request for app {appId} in language {language} was cancelled", appId, language);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching app details for app {appId} in language {language}", appId, language);
                return null;
            }
        }
    }
}