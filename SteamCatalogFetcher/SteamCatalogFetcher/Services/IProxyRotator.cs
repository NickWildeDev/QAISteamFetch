using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Proxy
{
    public interface IProxyRotator
    {
        Task<Proxy?> SelectProxyAsync();
        Task NotifyProxySuccessAsync(long proxyId);
        Task NotifyProxyFailureAsync(long proxyId);
        Task ResetAsync();
    }
}