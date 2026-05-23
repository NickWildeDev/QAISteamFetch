using SteamCatalogFetcher.Models;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public interface IProxyRotator
    {
        Proxy? GetNextProxy();
        void MarkProxyFailure(Proxy proxy);
        void MarkProxySuccess(Proxy proxy);
    }

    public class ProxyRotator : IProxyRotator
    {
        private readonly ProxyPool _proxyPool;
        private readonly ILogger _logger;
        private int _currentIndex = 0;
        private readonly string _strategy;

        public ProxyRotator(ProxyPool proxyPool, ILogger logger, string strategy = "roundrobin")
        {
            _proxyPool = proxyPool;
            _logger = logger;
            _strategy = strategy;
        }

        public Proxy? GetNextProxy()
        {
            var activeProxies = _proxyPool.GetActiveProxies();
            
            if (!activeProxies.Any())
            {
                _logger.Warning("No active proxies available");
                return null;
            }

            Proxy selectedProxy;

            switch (_strategy.ToLower())
            {
                case "roundrobin":
                    selectedProxy = GetRoundRobinProxy(activeProxies);
                    break;
                case "random":
                    selectedProxy = GetRandomProxy(activeProxies);
                    break;
                case "leastused":
                    selectedProxy = GetLeastUsedProxy(activeProxies);
                    break;
                default:
                    selectedProxy = GetRoundRobinProxy(activeProxies);
                    break;
            }

            return selectedProxy;
        }

        private Proxy GetRoundRobinProxy(List<Proxy> proxies)
        {
            lock (this)
            {
                var proxy = proxies[_currentIndex % proxies.Count];
                _currentIndex++;
                return proxy;
            }
        }

        private Proxy GetRandomProxy(List<Proxy> proxies)
        {
            var random = new Random();
            return proxies[random.Next(proxies.Count)];
        }

        private Proxy GetLeastUsedProxy(List<Proxy> proxies)
        {
            return proxies
                .OrderBy(p => p.LastUsed ?? DateTime.MinValue)
                .FirstOrDefault() ?? proxies.First();
        }

        public void MarkProxyFailure(Proxy proxy)
        {
            _proxyPool.MarkProxyFailure(proxy);
        }

        public void MarkProxySuccess(Proxy proxy)
        {
            _proxyPool.MarkProxySuccess(proxy);
        }
    }
}