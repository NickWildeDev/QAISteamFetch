using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Proxy
{
    public interface IProxyPool
    {
        Task InitializeAsync();
        Task<Proxy?> GetNextProxyAsync();
        Task MarkProxySuccessAsync(long proxyId);
        Task MarkProxyFailureAsync(long proxyId);
        Task<bool> ValidateProxyAsync(Proxy proxy);
        Task<IEnumerable<Proxy>> GetActiveProxiesAsync();
    }
}