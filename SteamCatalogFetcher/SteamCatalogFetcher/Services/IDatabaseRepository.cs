using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Database
{
    public interface IDatabaseRepository
    {
        Task InitializeDatabaseAsync();
        Task<bool> SaveSteamAppAsync(SteamApp app);
        Task<bool> SaveSteamAppLocalizationAsync(SteamAppLocalization localization);
        Task<bool> SaveSteamAppGenresAsync(IEnumerable<SteamAppGenre> genres);
        Task<bool> SaveSteamAppCategoriesAsync(IEnumerable<SteamAppCategory> categories);
        Task<bool> SaveSteamAppTagsAsync(IEnumerable<SteamAppTag> tags);
        Task<bool> AppExistsAsync(long appId);
        Task<bool> LocalizationExistsAsync(long appId, string languageCode);
        Task<int> GetProcessedAppsCountAsync();
        Task<int> GetProcessedLocalizationsCountAsync();
    }
}