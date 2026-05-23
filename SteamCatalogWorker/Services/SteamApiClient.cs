using System.Net.Http.Json;
using System.Text.Json;
using SteamCatalogWorker.Configuration;
using SteamCatalogWorker.Handlers;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Services;

public interface ISteamApiClient
{
    Task<List<App>> GetAppListAsync(CancellationToken cancellationToken);
    Task<AppDetails?> GetAppDetailsAsync(int appId, string language, CancellationToken cancellationToken);
}

public class SteamApiClient : ISteamApiClient
{
    private readonly HttpClient _httpClient;
    private readonly SteamApiSettings _settings;
    private readonly ProxyRotator _proxyRotator;
    private readonly ILogger<SteamApiClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public SteamApiClient(
        HttpClient httpClient,
        SteamApiSettings settings,
        ProxyRotator proxyRotator,
        ILogger<SteamApiClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings;
        _proxyRotator = proxyRotator;
        _logger = logger;
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadBuffer = 1024 * 1024
        };
    }

    public async Task<List<App>> GetAppListAsync(CancellationToken cancellationToken)
    {
        var url = $"{_settings.BaseUrl}/ISteamApps/GetAppList/v2/";
        
        _logger.LogInformation("Fetching app list from {Url}", url);

        var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var appListResponse = JsonSerializer.Deserialize<SteamAppListResponse>(content, _jsonOptions);

        if (appListResponse?.Applist?.Apps == null)
        {
            _logger.LogWarning("Empty or invalid app list response");
            return new List<App>();
        }

        var apps = appListResponse.Applist.Apps;
        _logger.LogInformation("Retrieved {Count} apps from Steam API", apps.Count);

        return apps;
    }

    public async Task<AppDetails?> GetAppDetailsAsync(int appId, string language, CancellationToken cancellationToken)
    {
        var url = $"{_settings.StoreBaseUrl}/api/appdetails?appids={appId}&l={language}";
        
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        
        int retryCount = 0;
        const int maxRetries = 3;

        while (retryCount < maxRetries)
        {
            try
            {
                var proxy = _proxyRotator.GetNextProxy();
                
                using var handler = new ProxyMiddleware(proxy, _logger);
                using var client = new HttpClient(handler);
                client.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);

                _logger.LogDebug("Fetching details for app {AppId} in {Language} (attempt {Retry})", 
                    appId, language, retryCount + 1);

                var response = await client.SendAsync(request, cancellationToken);
                var content = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.StatusCode == HttpStatusCode.TooManyRequests || 
                    (int)response.StatusCode == 429)
                {
                    _logger.LogWarning("Rate limited for app {AppId}, retrying...", appId);
                    proxy?.Let(p => _proxyRotator.ReportFailure(p));
                    await Task.Delay(1000 * (retryCount + 1), cancellationToken);
                    retryCount++;
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    proxy?.Let(p => _proxyRotator.ReportFailure(p));
                    _logger.LogWarning("Failed to fetch app {AppId} ({Language}): {Status}", 
                        appId, language, response.StatusCode);
                    return null;
                }

                proxy?.Let(p => _proxyRotator.ReportSuccess(p));

                // Parse the response - Steam returns a dictionary with appid as key
                var jsonResponse = JsonSerializer.Deserialize<Dictionary<string, SteamAppDetailsResponse>>(content, _jsonOptions);
                
                if (jsonResponse == null || !jsonResponse.TryGetValue(appId.ToString(), out var appDetailsResponse))
                {
                    _logger.LogDebug("No data for app {AppId} in {Language}", appId, language);
                    return null;
                }

                if (appDetailsResponse.Success != 1 || appDetailsResponse.Data == null)
                {
                    _logger.LogDebug("App {AppId} returned unsuccessful response in {Language}", appId, language);
                    return null;
                }

                return appDetailsResponse.Data;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogWarning(ex, "Timeout fetching app {AppId} ({Language}), retrying...", appId, language);
                retryCount++;
                await Task.Delay(500 * (retryCount + 1), cancellationToken);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "JSON parsing error for app {AppId} ({Language})", appId, language);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching app {AppId} ({Language})", appId, language);
                retryCount++;
                
                if (retryCount >= maxRetries)
                {
                    return null;
                }
                
                await Task.Delay(500 * (retryCount + 1), cancellationToken);
            }
        }

        return null;
    }
}

file static class Extensions
{
    public static T? Let<T>(this T? value, Action<T> action) where T : class
    {
        if (value != null)
        {
            action(value);
        }
        return value;
    }
}
