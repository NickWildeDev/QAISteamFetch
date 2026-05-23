using System.Text.Json;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Services;

public interface ILocalizationService
{
    Task ProcessAppAsync(int appId, List<string> languages, CancellationToken cancellationToken);
}

public class LocalizationService : ILocalizationService
{
    private readonly ISteamApiClient _steamClient;
    private readonly IDatabaseRepository _repository;
    private readonly SteamApiSettings _settings;
    private readonly ILogger<LocalizationService> _logger;

    public LocalizationService(
        ISteamApiClient steamClient,
        IDatabaseRepository repository,
        SteamApiSettings settings,
        ILogger<LocalizationService> logger)
    {
        _steamClient = steamClient;
        _repository = repository;
        _settings = settings;
        _logger = logger;
    }

    public async Task ProcessAppAsync(int appId, List<string> languages, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        bool appSaved = false;

        foreach (var language in languages)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                // Check if localization already exists
                if (await _repository.LocalizationExistsAsync(appId, language, cancellationToken))
                {
                    _logger.LogDebug("Skipping app {AppId} ({Language}) - already processed", appId, language);
                    continue;
                }

                _logger.LogDebug("Fetching app {AppId} details in {Language}", appId, language);
                
                var details = await _steamClient.GetAppDetailsAsync(appId, language, cancellationToken);
                
                if (details == null)
                {
                    _logger.LogDebug("No details for app {AppId} in {Language}", appId, language);
                    continue;
                }

                // Save main app data only once (from first successful language)
                if (!appSaved)
                {
                    await SaveMainAppDataAsync(appId, details, now, cancellationToken);
                    appSaved = true;
                }

                // Save localization data
                await SaveLocalizationDataAsync(appId, language, details, now, cancellationToken);

                // Mark as complete
                await _repository.MarkProcessingCompleteAsync(appId, language, cancellationToken);

                _logger.LogDebug("Saved app {AppId} ({Language})", appId, language);

                // Rate limiting
                await Task.Delay(_settings.RequestDelayMs, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing app {AppId} in {Language}", appId, language);
            }
        }
    }

    private async Task SaveMainAppDataAsync(int appId, AppDetails details, DateTime now, CancellationToken cancellationToken)
    {
        var app = new SteamApp
        {
            Id = appId,
            Type = details.Type ?? "unknown",
            IsFree = details.IsFree,
            HeaderImage = details.HeaderImage,
            CapsuleImage = details.CapsuleImage ?? details.CapsuleImagev5,
            ReleaseDate = ParseReleaseDate(details.ReleaseDate),
            Developers = details.Developers?.Select(d => d.Name).Where(n => !string.IsNullOrEmpty(n)).ToArray() ?? Array.Empty<string>(),
            Publishers = details.Publishers?.Select(p => p.Name).Where(n => !string.IsNullOrEmpty(n)).ToArray() ?? Array.Empty<string>(),
            PriceOverview = details.PriceOverview != null ? JsonSerializer.Serialize(details.PriceOverview) : null,
            Platforms = details.Platforms != null ? JsonSerializer.Serialize(details.Platforms) : "{}",
            MetacriticScore = details.Metacritic?.Score > 0 ? (short?)details.Metacritic.Score : null,
            RecommendationsTotal = details.Recommendations?.Total,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.SaveAppAsync(app, cancellationToken);
    }

    private async Task SaveLocalizationDataAsync(int appId, string language, AppDetails details, DateTime now, CancellationToken cancellationToken)
    {
        var localization = new SteamAppLocalization
        {
            AppId = appId,
            LanguageCode = language,
            Name = details.Name ?? "Unknown",
            ShortDescription = details.ShortDescription ?? "",
            AboutTheGame = details.AboutTheGame ?? details.DetailedDescription ?? "",
            SupportedLanguages = details.SupportedLanguages ?? "",
            Website = details.Website,
            PcRequirements = details.PcRequirements != null ? JsonSerializer.Serialize(details.PcRequirements) : null,
            MacRequirements = details.MacRequirements != null ? JsonSerializer.Serialize(details.MacRequirements) : null,
            LinuxRequirements = details.LinuxRequirements != null ? JsonSerializer.Serialize(details.LinuxRequirements) : null,
            LegalNotice = details.LegalNotice?.Notice,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.SaveLocalizationAsync(localization, cancellationToken);

        // Save genres
        if (details.Genres?.Items != null && details.Genres.Items.Any())
        {
            var genres = details.Genres.Items.Select((g, index) => new SteamAppGenre
            {
                AppId = appId,
                LanguageCode = language,
                GenreId = int.TryParse(g.Id, out var id) ? id : index,
                GenreName = g.Description ?? "Unknown"
            }).ToList();

            await _repository.SaveGenresAsync(genres, cancellationToken);
        }

        // Save categories
        if (details.Categories?.Items != null && details.Categories.Items.Any())
        {
            var categories = details.Categories.Items.Select(c => new SteamAppCategory
            {
                AppId = appId,
                LanguageCode = language,
                CategoryId = c.Id,
                CategoryName = c.Description ?? "Unknown"
            }).ToList();

            await _repository.SaveCategoriesAsync(categories, cancellationToken);
        }

        // Save tags
        if (details.Tags != null && details.Tags.Any())
        {
            var tags = details.Tags.Select(t => new SteamAppTag
            {
                AppId = appId,
                LanguageCode = language,
                TagName = t.Key,
                TagCount = int.TryParse(t.Value, out var count) ? count : null
            }).ToList();

            await _repository.SaveTagsAsync(tags, cancellationToken);
        }
    }

    private static DateTime? ParseReleaseDate(ReleaseDate? releaseDate)
    {
        if (releaseDate == null || string.IsNullOrEmpty(releaseDate.Date))
            return null;

        if (DateTime.TryParse(releaseDate.Date, out var date))
            return date;

        // Try parsing common formats
        var formats = new[] { "MMM d, yyyy", "MMMM d, yyyy", "d MMM, yyyy", "yyyy-MM-dd" };
        
        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(releaseDate.Date, format, 
                System.Globalization.CultureInfo.InvariantCulture, 
                System.Globalization.DateTimeStyles.None, out date))
            {
                return date;
            }
        }

        return null;
    }
}
