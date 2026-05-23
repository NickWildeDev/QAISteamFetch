using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Proxy
{
    public class ProxyRotator : IProxyRotator
    {
        private readonly ILogger<ProxyRotator> _logger;
        private readonly IProxyPool _proxyPool;
        private readonly ProxyConfig _config;
        private readonly object _lock = new object();
        private int _lastUsedIndex = -1;

        public ProxyRotator(ILogger<ProxyRotator> logger, IProxyPool proxyPool, IOptions<ProxyConfig> config)
        {
            _logger = logger;
            _proxyPool = proxyPool;
            _config = config.Value;
        }

        public async Task<Proxy?> SelectProxyAsync()
        {
            if (!_config.Enabled)
            {
                return null; // Direct connection
            }

            var proxy = await _proxyPool.GetNextProxyAsync();
            
            if (proxy == null)
            {
                _logger.LogWarning("No available proxies. Using direct connection.");
                return null;
            }

            _logger.LogDebug("Selected proxy: {host}:{port}", proxy.Host, proxy.Port);
            return proxy;
        }

        public async Task NotifyProxySuccessAsync(long proxyId)
        {
            await _proxyPool.MarkProxySuccessAsync(proxyId);
        }

        public async Task NotifyProxyFailureAsync(long proxyId)
        {
            await _proxyPool.MarkProxyFailureAsync(proxyId);
        }

        public async Task ResetAsync()
        {
            _lastUsedIndex = -1;
        }
    }
}