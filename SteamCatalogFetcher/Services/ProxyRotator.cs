using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services
{
    public class ProxyRotator
    {
        private readonly ProxyPool _proxyPool;
        private readonly ILogger<ProxyRotator> _logger;
        private readonly IConfiguration _configuration;
        private readonly string _rotationStrategy;
        private int _currentIndex = 0;

        public ProxyRotator(ProxyPool proxyPool, ILogger<ProxyRotator> logger, IConfiguration configuration)
        {
            _proxyPool = proxyPool;
            _logger = logger;
            _configuration = configuration;
            _rotationStrategy = _configuration.GetValue<string>("Proxy:RotationStrategy", "roundrobin");
        }

        public Proxy? GetNextProxy()
        {
            var activeProxies = _proxyPool.GetAllProxies().Where(p => p.IsActive).ToList();

            if (!activeProxies.Any())
            {
                _logger.LogWarning("No active proxies available");
                return null;
            }

            Proxy? selectedProxy = null;

            switch (_rotationStrategy.ToLower())
            {
                case "roundrobin":
                    selectedProxy = GetRoundRobinProxy(activeProxies);
                    break;
                case "random":
                    selectedProxy = _proxyPool.GetRandomActiveProxy();
                    break;
                case "leastused":
                    selectedProxy = GetLeastUsedProxy(activeProxies);
                    break;
                default:
                    selectedProxy = GetRoundRobinProxy(activeProxies);
                    break;
            }

            if (selectedProxy != null)
            {
                _logger.LogDebug("Selected proxy: {Host}:{Port}", selectedProxy.Host, selectedProxy.Port);
            }

            return selectedProxy;
        }

        private Proxy GetRoundRobinProxy(List<Proxy> activeProxies)
        {
            if (!_proxyPool.GetAllProxies().Any())
            {
                return null!;
            }

            var proxy = activeProxies[_currentIndex % activeProxies.Count];
            _currentIndex++;
            return proxy;
        }

        private Proxy GetLeastUsedProxy(List<Proxy> activeProxies)
        {
            return activeProxies
                .OrderBy(p => p.LastUsed ?? DateTime.MinValue)
                .FirstOrDefault()!;
        }

        public void MarkProxySuccess(Proxy proxy)
        {
            _proxyPool.MarkProxySuccess(proxy);
        }

        public void MarkProxyFailure(Proxy proxy)
        {
            _proxyPool.MarkProxyFailure(proxy);
        }
    }
}