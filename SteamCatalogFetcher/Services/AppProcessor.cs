using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services
{
    public class AppProcessor
    {
        private readonly SteamApiClient _steamApiClient;
        private readonly DatabaseRepository _databaseRepository;
        private readonly LocalizationService _localizationService;
        private readonly ILogger<AppProcessor> _logger;
        private readonly IConfiguration _configuration;
        private readonly int _batchSize;

        public AppProcessor(
            SteamApiClient steamApiClient,
            DatabaseRepository databaseRepository,
            LocalizationService localizationService,
            ILogger<AppProcessor> logger,
            IConfiguration configuration)
        {
            _steamApiClient = steamApiClient;
            _databaseRepository = databaseRepository;
            _localizationService = localizationService;
            _logger = logger;
            _configuration = configuration;
            _batchSize = _configuration.GetValue<int>("SteamApi:BatchSize", 20);
        }

        public async Task ProcessAppsAsync(List<AppInfo> apps, CancellationToken cancellationToken = default)
        {
            var processedAppIds = (await _databaseRepository.GetProcessedAppIdsAsync()).ToHashSet();
            var appsToProcess = apps
                .Where(a => !processedAppIds.Contains(a.AppId) && !string.IsNullOrWhiteSpace(a.Name))
                .ToList();

            _logger.LogInformation("Found {TotalCount} total apps, {UnprocessedCount} unprocessed apps to fetch", 
                apps.Count, appsToProcess.Count);

            if (!appsToProcess.Any())
            {
                _logger.LogInformation("All apps have been processed. Nothing to do.");
                return;
            }

            var processedCount = 0;
            var skippedCount = 0;

            for (int i = 0; i < appsToProcess.Count; i += _batchSize)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Cancellation requested during batch processing. Stopping.");
                    break;
                }

                var batch = appsToProcess.Skip(i).Take(_batchSize).ToList();
                _logger.LogInformation("Processing batch {BatchNumber}/{TotalBatches} with {BatchSize} apps", 
                    (i / _batchSize) + 1, (int)Math.Ceiling((double)appsToProcess.Count / _batchSize), batch.Count);

                foreach (var appInfo in batch)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("Cancellation requested during app processing. Stopping.");
                        return;
                    }

                    try
                    {
                        // First, get English details to check if it's a game
                        var englishDetails = await _steamApiClient.GetAppDetailsAsync(appInfo.AppId, "english", cancellationToken);

                        if (englishDetails == null)
                        {
                            _logger.LogWarning("No details found for app {AppId} ({AppName}), skipping", 
                                appInfo.AppId, appInfo.Name);
                            skippedCount++;
                            continue;
                        }

                        // Only process games
                        if (!string.Equals(englishDetails.Type, "game", StringComparison.OrdinalIgnoreCase))
                        {
                            _logger.LogDebug("Skipping app {AppId} ({AppName}) - not a game (type: {Type})", 
                                appInfo.AppId, appInfo.Name, englishDetails.Type);
                            skippedCount++;
                            continue;
                        }

                        // Create and save the main app record
                        var steamApp = new SteamApp
                        {
                            Id = appInfo.AppId,
                            Type = englishDetails.Type,
                            IsFree = englishDetails.IsFree,
                            HeaderImage = englishDetails.HeaderImage,
                            CapsuleImage = englishDetails.CapsuleImage,
                            ReleaseDate = ParseReleaseDate(englishDetails.ReleaseDate?.Date),
                            Developers = englishDetails.Developers?.Where(d => !string.IsNullOrEmpty(d)).ToList(),
                            Publishers = englishDetails.Publishers?.Where(p => !string.IsNullOrEmpty(p)).ToList(),
                            PriceOverview = englishDetails.PriceOverview,
                            Platforms = englishDetails.Platforms,
                            MetacriticScore = englishDetails.Metacritic?.Score,
                            RecommendationsTotal = englishDetails.Recommendations?.Total
                        };

                        await _databaseRepository.UpsertSteamAppAsync(steamApp);

                        // Process localizations for all languages
                        await _localizationService.ProcessAppLocalizationsAsync(appInfo.AppId, cancellationToken);

                        processedCount++;
                        
                        if (processedCount % 50 == 0)
                        {
                            _logger.LogInformation("Progress: Processed {ProcessedCount}/{TotalToProcess} apps, Skipped {SkippedCount}", 
                                processedCount, appsToProcess.Count, skippedCount);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing app {AppId} ({AppName})", appInfo.AppId, appInfo.Name);
                        skippedCount++;
                    }
                }
            }

            _logger.LogInformation("Completed processing. Processed: {ProcessedCount}, Skipped: {SkippedCount}", 
                processedCount, skippedCount);
        }

        private DateOnly? ParseReleaseDate(string? dateString)
        {
            if (string.IsNullOrEmpty(dateString))
                return null;

            if (DateOnly.TryParse(dateString, out var date))
                return date;

            return null;
        }
    }
}