using SteamCatalogFetcher.Models;
using SteamCatalogFetcher.Configurations;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public interface IAppProcessor
    {
        Task ProcessAppAsync(AppInfo appInfo, CancellationToken cancellationToken = default);
    }

    public class AppProcessor : IAppProcessor
    {
        private readonly ISteamApiClient _steamApiClient;
        private readonly IDatabaseRepository _databaseRepository;
        private readonly ILocalizationService _localizationService;
        private readonly SteamApiConfiguration _config;
        private readonly ILogger _logger;

        public AppProcessor(
            ISteamApiClient steamApiClient, 
            IDatabaseRepository databaseRepository,
            ILocalizationService localizationService,
            SteamApiConfiguration config,
            ILogger logger)
        {
            _steamApiClient = steamApiClient;
            _databaseRepository = databaseRepository;
            _localizationService = localizationService;
            _config = config;
            _logger = logger;
        }

        public async Task ProcessAppAsync(AppInfo appInfo, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
                return;

            try
            {
                // Check if app has already been processed
                var exists = await _databaseRepository.AppExistsAsync(appInfo.AppId);
                if (exists)
                {
                    _logger.Debug("App {AppId} ({AppName}) already exists in database, skipping", appInfo.AppId, appInfo.Name);
                    return;
                }

                _logger.Information("Processing app {AppId} ({AppName})", appInfo.AppId, appInfo.Name);

                // Fetch details in each language
                SteamAppDetail? appDetail = null;
                foreach (var language in _config.Languages)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    appDetail = await _steamApiClient.GetAppDetailsAsync(appInfo.AppId, language, cancellationToken);
                    if (appDetail != null)
                    {
                        // Only process if it's a game (not DLC, software, etc.)
                        if (appDetail.Type?.ToLower() != "game")
                        {
                            _logger.Debug("Skipping app {AppId} as it's not a game (type: {Type})", appInfo.AppId, appDetail.Type);
                            return;
                        }
                        
                        break; // Got the details in the first successful language
                    }

                    // Wait before next attempt to be respectful to the API
                    await Task.Delay(_config.RequestDelayMs, cancellationToken);
                }

                if (appDetail == null)
                {
                    _logger.Warning("Could not fetch details for app {AppId}", appInfo.AppId);
                    return;
                }

                // Convert to SteamApp model
                var steamApp = new SteamApp
                {
                    Id = appInfo.AppId,
                    Type = appDetail.Type,
                    IsFree = appDetail.IsFree,
                    HeaderImage = appDetail.HeaderImage,
                    CapsuleImage = appDetail.CapsuleImage,
                    Developers = appDetail.Developers ?? Array.Empty<string>(),
                    Publishers = appDetail.Publishers ?? Array.Empty<string>(),
                    PriceOverview = appDetail.PriceOverview,
                    Platforms = appDetail.Platforms,
                    MetacriticScore = appDetail.Metacritic?.Score,
                    RecommendationsTotal = appDetail.Recommendations?.Total
                };

                // Parse release date
                if (!string.IsNullOrEmpty(appDetail.ReleaseDate?.DateString))
                {
                    try
                    {
                        // Steam date format is usually like "Dec 12, 2013"
                        // We'll try to parse it, or handle "Coming soon" cases
                        if (DateTime.TryParse(appDetail.ReleaseDate.DateString, out var parsedDate))
                        {
                            steamApp.ReleaseDate = parsedDate;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning(ex, "Could not parse release date '{ReleaseDate}' for app {AppId}", 
                            appDetail.ReleaseDate?.DateString, appInfo.AppId);
                    }
                }

                // Save app to database
                await _databaseRepository.UpsertAppAsync(steamApp);

                // Process localizations for all languages
                await _localizationService.ProcessAppLocalizationsAsync(appInfo.AppId, appDetail, cancellationToken);

                _logger.Information("Successfully processed app {AppId} ({AppName})", appInfo.AppId, appInfo.Name);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error processing app {AppId} ({AppName})", appInfo.AppId, appInfo.Name);
            }
        }
    }
}