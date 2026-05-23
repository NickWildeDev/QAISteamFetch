using SteamCatalogWorker.Configuration;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Services;

public class ProxyRotator
{
    private readonly ProxyPool _proxyPool;
    private readonly ProxySettings _settings;
    private readonly ILogger<ProxyRotator> _logger;
    private int _currentIndex;
    private readonly object _lock = new();

    public ProxyRotator(ProxyPool proxyPool, ProxySettings settings, ILogger<ProxyRotator> logger)
    {
        _proxyPool = proxyPool;
        _settings = settings;
        _logger = logger;
        _currentIndex = 0;
    }

    public ProxyInfo? GetNextProxy()
    {
        if (!_settings.Enabled)
        {
            return null;
        }

        lock (_lock)
        {
            if (_proxyPool.TryGetProxy(out var proxy))
            {
                _currentIndex++;
                return proxy;
            }
        }

        return null;
    }

    public void ReportSuccess(ProxyInfo proxy)
    {
        _proxyPool.MarkSuccess(proxy.Id);
    }

    public void ReportFailure(ProxyInfo proxy)
    {
        _proxyPool.MarkFailure(proxy.Id);
        _logger.LogWarning("Proxy {Host}:{Port} reported failure (count: {FailureCount})", 
            proxy.Host, proxy.Port, proxy.FailureCount);
    }

    public ProxyStatistics GetStatistics()
    {
        return _proxyPool.GetStatistics();
    }
}
