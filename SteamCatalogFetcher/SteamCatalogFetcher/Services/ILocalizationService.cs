using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services
{
    public interface ILocalizationService
    {
        Task ProcessAppLocalizationsAsync(int appId, SteamAppDetail detail, CancellationToken cancellationToken);
    }
}