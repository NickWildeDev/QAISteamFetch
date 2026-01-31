using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services
{
    public class LocalizationService
    {
        private readonly SteamApiClient _steamApiClient;
        private readonly DatabaseRepository _databaseRepository;
        private readonly ILogger<LocalizationService> _logger;
        private readonly IConfiguration _configuration;
        private readonly List<string> _languages;

        public LocalizationService(
            SteamApiClient steamApiClient, 
            DatabaseRepository databaseRepository,
            ILogger<LocalizationService> logger,
            IConfiguration configuration)
        {
            _steamApiClient = steamApiClient;
            _databaseRepository = databaseRepository;
            _logger = logger;
            _configuration = configuration;
            
            _languages = _configuration.GetSection("SteamApi:Languages").Get<List<string>>() 
                ?? new List<string> { "english" };
        }

        public async Task ProcessAppLocalizationsAsync(long appId, CancellationToken cancellationToken = default)
        {
            var existingLanguages = (await _databaseRepository.GetProcessedLanguagesForAppAsync(appId)).ToHashSet();
            var languagesToProcess = _languages.Except(existingLanguages).ToList();

            if (!languagesToProcess.Any())
            {
                _logger.LogDebug("All languages already processed for app {AppId}", appId);
                return;
            }

            _logger.LogInformation("Processing {LanguageCount} languages for app {AppId}: [{Languages}]", 
                languagesToProcess.Count, appId, string.Join(", ", languagesToProcess));

            foreach (var language in languagesToProcess)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Cancellation requested while processing app {AppId}, language {Language}", 
                        appId, language);
                    return;
                }

                try
                {
                    var appData = await _steamApiClient.GetAppDetailsAsync(appId, language, cancellationToken);
                    
                    if (appData == null)
                    {
                        _logger.LogWarning("No data received for app {AppId} in language {Language}", appId, language);
                        continue;
                    }

                    // Only process games
                    if (!string.Equals(appData.Type, "game", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogDebug("Skipping app {AppId} ({AppName}) - not a game (type: {Type})", 
                            appId, appData.Name, appData.Type);
                        continue;
                    }

                    // Create and save localization
                    var localization = new SteamAppLocalization
                    {
                        AppId = appId,
                        LanguageCode = language,
                        Name = appData.Name,
                        ShortDescription = appData.ShortDescription,
                        AboutTheGame = appData.AboutTheGame,
                        SupportedLanguages = appData.SupportedLanguages,
                        Website = appData.Website,
                        PcRequirements = appData.PcRequirements,
                        MacRequirements = appData.MacRequirements,
                        LinuxRequirements = appData.LinuxRequirements,
                        LegalNotice = appData.LegalNotice
                    };

                    await _databaseRepository.UpsertSteamAppLocalizationAsync(localization);

                    // Save genres
                    if (appData.Genres != null)
                    {
                        var genres = appData.Genres.Select(g => new SteamAppGenre
                        {
                            AppId = appId,
                            LanguageCode = language,
                            GenreId = g.Id,
                            GenreName = g.Description
                        }).ToList();

                        await _databaseRepository.InsertSteamAppGenresAsync(genres);
                    }

                    // Save categories
                    if (appData.Categories != null)
                    {
                        var categories = appData.Categories.Select(c => new SteamAppCategory
                        {
                            AppId = appId,
                            LanguageCode = language,
                            CategoryId = c.Id,
                            CategoryName = c.Description
                        }).ToList();

                        await _databaseRepository.InsertSteamAppCategoriesAsync(categories);
                    }

                    // Save tags
                    if (appData.Tags != null)
                    {
                        var tags = appData.Tags.Select((tag, index) => new SteamAppTag
                        {
                            AppId = appId,
                            LanguageCode = language,
                            TagName = tag,
                            TagCount = null // Steam doesn't provide tag counts in the API response
                        }).ToList();

                        await _databaseRepository.InsertSteamAppTagsAsync(tags);
                    }

                    _logger.LogDebug("Successfully processed localization for app {AppId} in language {Language}", 
                        appId, language);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing localization for app {AppId} in language {Language}", 
                        appId, language);
                }
            }
        }

        public List<string> GetAvailableLanguages()
        {
            return _languages.ToList();
        }
    }
}