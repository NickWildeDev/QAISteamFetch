using System.Text.Json;
using SteamCatalogFetcher.Models;
using SteamCatalogFetcher.Configurations;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public interface ISteamApiClient
    {
        Task<List<AppInfo>?> GetAppListAsync(CancellationToken cancellationToken = default);
        Task<SteamAppDetail?> GetAppDetailsAsync(long appId, string language, CancellationToken cancellationToken = default);
    }

    public class SteamApiClient : ISteamApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly SteamApiConfiguration _config;
        private readonly ILogger _logger;

        public SteamApiClient(HttpClient httpClient, SteamApiConfiguration config, ILogger logger)
        {
            _httpClient = httpClient;
            _config = config;
            _logger = logger;
        }

        public async Task<List<AppInfo>?> GetAppListAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var url = $"{_config.BaseUrl}/ISteamApps/GetAppList/v2/";
                _logger.Information("Fetching app list from {Url}", url);

                var response = await _httpClient.GetAsync(url, cancellationToken);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.Error("Failed to fetch app list. Status: {StatusCode}, Reason: {ReasonPhrase}", 
                        response.StatusCode, response.ReasonPhrase);
                    return null;
                }

                var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                var appListResponse = JsonSerializer.Deserialize<SteamAppResponse>(jsonContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return appListResponse?.AppList?.Apps;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error fetching app list");
                return null;
            }
        }

        public async Task<SteamAppDetail?> GetAppDetailsAsync(long appId, string language, CancellationToken cancellationToken = default)
        {
            try
            {
                var url = $"{_config.StoreBaseUrl}/api/appdetails?appids={appId}&l={language}";
                _logger.Debug("Fetching app details for {AppId} in {Language} from {Url}", appId, language, url);

                var response = await _httpClient.GetAsync(url, cancellationToken);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.Warning("Failed to fetch app details for {AppId} in {Language}. Status: {StatusCode}, Reason: {ReasonPhrase}", 
                        appId, language, response.StatusCode, response.ReasonPhrase);
                    return null;
                }

                var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                
                // Some apps might return invalid JSON or HTML instead of JSON
                if (string.IsNullOrWhiteSpace(jsonContent) || jsonContent.StartsWith("<!DOCTYPE") || jsonContent.Contains("<html>"))
                {
                    _logger.Warning("Invalid response received for app {AppId} in {Language}", appId, language);
                    return null;
                }

                using var document = JsonDocument.Parse(jsonContent);
                
                // Check if the response contains the app ID we requested
                if (!document.RootElement.TryGetProperty(appId.ToString(), out var appElement))
                {
                    _logger.Warning("App {AppId} not found in response for language {Language}", appId, language);
                    return null;
                }

                // Check if the app data is valid
                if (!appElement.GetProperty("success").GetBoolean())
                {
                    _logger.Debug("App {AppId} returned success=false for language {Language}", appId, language);
                    return null;
                }

                var appData = appElement.GetProperty("data");
                var appDetail = JsonSerializer.Deserialize<SteamAppDetail>(appData.GetRawText(), new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return appDetail;
            }
            catch (JsonException ex)
            {
                _logger.Error(ex, "JSON parsing error for app {AppId} in {Language}", appId, language);
                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error fetching app details for {AppId} in {Language}", appId, language);
                return null;
            }
        }
    }
}