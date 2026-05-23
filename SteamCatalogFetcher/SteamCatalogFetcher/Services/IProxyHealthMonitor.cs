namespace SteamCatalogFetcher.Services.Proxy
{
    public interface IProxyHealthMonitor
    {
        Task StartMonitoringAsync();
        Task StopMonitoringAsync();
        Task<bool> IsHealthyAsync();
    }
}