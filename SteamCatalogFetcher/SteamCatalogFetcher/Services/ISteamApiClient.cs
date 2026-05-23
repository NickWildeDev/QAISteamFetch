using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Api
{
    public interface ISteamApiClient
    {
        Task<List<SteamAppBasic>?> GetAppListAsync(CancellationToken cancellationToken);
        Task<SteamAppDetail?> GetAppDetailsAsync(int appId, string language, CancellationToken cancellationToken);
    }
}