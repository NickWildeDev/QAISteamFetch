using SteamCatalogFetcher.Models;
using SteamCatalogFetcher.Configurations;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public interface ILocalizationService
    {
        Task ProcessAppLocalizationsAsync(long appId, SteamAppDetail detail, CancellationToken cancellationToken = default);
    }

    public class LocalizationService : ILocalizationService
    {
        private readonly IDatabaseRepository _databaseRepository;
        private readonly SteamApiConfiguration _config;
        private readonly ILogger _logger;

        public LocalizationService(IDatabaseRepository databaseRepository, SteamApiConfiguration config, ILogger logger)
        {
            _databaseRepository = databaseRepository;
            _config = config;
            _logger = logger;
        }

        public async Task ProcessAppLocalizationsAsync(long appId, SteamAppDetail detail, CancellationToken cancellationToken = default)
        {
            foreach (var language in _config.Languages)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    // Skip if this language has already been processed for this app
                    var exists = await _databaseRepository.LocalizationExistsAsync(appId, language);
                    if (exists)
                    {
                        _logger.Debug("Localization for app {AppId} in {Language} already exists, skipping", appId, language);
                        continue;
                    }

                    var localization = new SteamAppLocalization
                    {
                        AppId = appId,
                        LanguageCode = language,
                        Name = detail.Name,
                        ShortDescription = detail.ShortDescription,
                        AboutTheGame = detail.AboutTheGame,
                        SupportedLanguages = detail.SupportedLanguages,
                        Website = detail.Website,
                        PcRequirements = detail.PcRequirements,
                        MacRequirements = detail.MacRequirements,
                        LinuxRequirements = detail.LinuxRequirements,
                        LegalNotice = detail.LegalNotice
                    };

                    await _databaseRepository.UpsertLocalizationAsync(localization);

                    // Process genres
                    if (detail.Genres != null)
                    {
                        foreach (var genre in detail.Genres)
                        {
                            var appGenre = new SteamAppGenre
                            {
                                AppId = appId,
                                LanguageCode = language,
                                GenreId = genre.Id,
                                GenreName = genre.Description
                            };
                            
                            await _databaseRepository.InsertGenreAsync(appGenre);
                        }
                    }

                    // Process categories
                    if (detail.Categories != null)
                    {
                        foreach (var category in detail.Categories)
                        {
                            var appCategory = new SteamAppCategory
                            {
                                AppId = appId,
                                LanguageCode = language,
                                CategoryId = category.Id,
                                CategoryName = category.Description
                            };
                            
                            await _databaseRepository.InsertCategoryAsync(appCategory);
                        }
                    }

                    // Process tags
                    if (detail.Tags != null)
                    {
                        // Note: Steam API doesn't provide tag counts in appdetails, so we'll set them as null
                        foreach (var tagName in detail.Tags)
                        {
                            var appTag = new SteamAppTag
                            {
                                AppId = appId,
                                LanguageCode = language,
                                TagName = tagName,
                                TagCount = null
                            };
                            
                            await _databaseRepository.InsertTagAsync(appTag);
                        }
                    }

                    _logger.Debug("Processed localization for app {AppId} in {Language}", appId, language);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error processing localization for app {AppId} in {Language}", appId, language);
                }

                // Small delay between language processing to be respectful to the API
                await Task.Delay(50, cancellationToken);
            }
        }
    }
}