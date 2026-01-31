using System.Text.Json;
using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services
{
    public class SteamApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<SteamApiClient> _logger;
        private readonly IConfiguration _configuration;
        private readonly int _requestDelayMs;
        private readonly int _maxRetries;

        public SteamApiClient(HttpClient httpClient, ILogger<SteamApiClient> logger, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _configuration = configuration;
            _requestDelayMs = _configuration.GetValue<int>("SteamApi:RequestDelayMs", 200);
            _maxRetries = _configuration.GetValue<int>("SteamApi:MaxRetries", 3);
        }

        public async Task<List<AppInfo>?> GetAppListAsync(CancellationToken cancellationToken = default)
        {
            var baseUrl = _configuration.GetValue<string>("SteamApi:BaseUrl", "https://api.steampowered.com");
            var url = $"{baseUrl}/ISteamApps/GetAppList/v2/";

            for (int attempt = 1; attempt <= _maxRetries; attempt++)
            {
                try
                {
                    _logger.LogDebug("Fetching app list (attempt {Attempt}) from {Url}", attempt, url);
                    
                    var response = await _httpClient.GetAsync(url, cancellationToken);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                        var appListResponse = JsonSerializer.Deserialize<SteamAppListResponse>(
                            jsonContent, 
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                        _logger.LogInformation("Successfully fetched {Count} apps from Steam", 
                            appListResponse?.AppList?.Apps?.Count ?? 0);

                        return appListResponse?.AppList?.Apps;
                    }
                    else
                    {
                        _logger.LogWarning("Failed to fetch app list (attempt {Attempt}): {StatusCode} - {Reason}", 
                            attempt, response.StatusCode, response.ReasonPhrase);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error fetching app list (attempt {Attempt})", attempt);
                }

                if (attempt < _maxRetries)
                {
                    var delay = TimeSpan.FromMilliseconds(_requestDelayMs * Math.Pow(2, attempt - 1)); // Exponential backoff
                    _logger.LogDebug("Waiting {Delay}ms before retry {Attempt}/{MaxRetries}", 
                        delay.TotalMilliseconds, attempt + 1, _maxRetries);
                    
                    await Task.Delay(delay, cancellationToken);
                }
            }

            _logger.LogError("Failed to fetch app list after {MaxRetries} attempts", _maxRetries);
            return null;
        }

        public async Task<AppData?> GetAppDetailsAsync(long appId, string language, CancellationToken cancellationToken = default)
        {
            var storeBaseUrl = _configuration.GetValue<string>("SteamApi:StoreBaseUrl", "https://store.steampowered.com");
            var url = $"{storeBaseUrl}/api/appdetails?appids={appId}&l={language}";

            for (int attempt = 1; attempt <= _maxRetries; attempt++)
            {
                try
                {
                    _logger.LogDebug("Fetching details for app {AppId} in language {Language} (attempt {Attempt})", 
                        appId, language, attempt);
                    
                    var response = await _httpClient.GetAsync(url, cancellationToken);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                        
                        // Steam API returns a dictionary with appid as key
                        var appDetailsDict = JsonSerializer.Deserialize<Dictionary<string, AppDetailsData>>(
                            jsonContent, 
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                        if (appDetailsDict != null && appDetailsDict.TryGetValue(appId.ToString(), out var appDetails))
                        {
                            if (appDetails?.Success == true && appDetails.Data != null)
                            {
                                _logger.LogDebug("Successfully fetched details for app {AppId} in language {Language}", 
                                    appId, language);
                                
                                // Add a small delay to respect rate limits
                                await Task.Delay(_requestDelayMs, cancellationToken);
                                
                                return appDetails.Data;
                            }
                            else
                            {
                                _logger.LogWarning("App {AppId} in language {Language} returned success=false or no data (attempt {Attempt})", 
                                    appId, language, attempt);
                            }
                        }
                        else
                        {
                            _logger.LogWarning("Could not parse response for app {AppId} in language {Language} (attempt {Attempt})", 
                                appId, language, attempt);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Failed to fetch details for app {AppId} in language {Language} (attempt {Attempt}): {StatusCode} - {Reason}", 
                            appId, language, attempt, response.StatusCode, response.ReasonPhrase);
                    }
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogError(jsonEx, "JSON parsing error for app {AppId} in language {Language} (attempt {Attempt})", 
                        appId, language, attempt);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error fetching details for app {AppId} in language {Language} (attempt {Attempt})", 
                        appId, language, attempt);
                }

                if (attempt < _maxRetries)
                {
                    var delay = TimeSpan.FromMilliseconds(_requestDelayMs * Math.Pow(2, attempt - 1)); // Exponential backoff
                    _logger.LogDebug("Waiting {Delay}ms before retry for app {AppId} in language {Language}", 
                        delay.TotalMilliseconds, appId, language);
                    
                    await Task.Delay(delay, cancellationToken);
                }
            }

            _logger.LogWarning("Failed to fetch details for app {AppId} in language {Language} after {MaxRetries} attempts", 
                appId, language, _maxRetries);
            
            return null;
        }
    }
}