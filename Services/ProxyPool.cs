using SteamCatalogFetcher.Models;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public class ProxyPool
    {
        private readonly List<Proxy> _proxies = new();
        private readonly ILogger _logger;
        private readonly object _lock = new();

        public ProxyPool(ILogger logger)
        {
            _logger = logger;
        }

        public void AddProxy(Proxy proxy)
        {
            lock (_lock)
            {
                _proxies.Add(proxy);
            }
        }

        public void AddProxies(IEnumerable<Proxy> proxies)
        {
            lock (_lock)
            {
                _proxies.AddRange(proxies);
            }
        }

        public async Task LoadProxiesFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                _logger.Warning("Proxy file does not exist: {FilePath}", filePath);
                return;
            }

            var lines = await File.ReadAllLinesAsync(filePath);
            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();
                if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("#"))
                    continue;

                try
                {
                    var proxy = ParseProxyLine(trimmedLine);
                    if (proxy != null)
                    {
                        AddProxy(proxy);
                        _logger.Information("Loaded proxy: {Host}:{Port}", proxy.Host, proxy.Port);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Failed to parse proxy line: {Line}", line);
                }
            }
        }

        private Proxy? ParseProxyLine(string line)
        {
            // Format: host:port:user:pass or host:port
            var parts = line.Split(':');
            
            if (parts.Length < 2)
                return null;

            var proxy = new Proxy
            {
                Host = parts[0],
                Port = int.Parse(parts[1])
            };

            if (parts.Length >= 4)
            {
                proxy.Username = parts[2];
                proxy.Password = parts[3];
            }

            return proxy;
        }

        public List<Proxy> GetActiveProxies()
        {
            lock (_lock)
            {
                return _proxies.Where(p => p.IsActive).ToList();
            }
        }

        public void MarkProxyFailure(Proxy proxy)
        {
            lock (_lock)
            {
                var existingProxy = _proxies.FirstOrDefault(p => p.Id == proxy.Id);
                if (existingProxy != null)
                {
                    existingProxy.FailureCount++;
                    existingProxy.LastUsed = DateTime.UtcNow;
                    
                    if (existingProxy.FailureCount >= 3) // configurable
                    {
                        existingProxy.IsActive = false;
                        _logger.Warning("Proxy {Host}:{Port} marked as inactive due to too many failures", 
                            existingProxy.Host, existingProxy.Port);
                    }
                }
            }
        }

        public void MarkProxySuccess(Proxy proxy)
        {
            lock (_lock)
            {
                var existingProxy = _proxies.FirstOrDefault(p => p.Id == proxy.Id);
                if (existingProxy != null)
                {
                    existingProxy.FailureCount = 0;
                    existingProxy.LastUsed = DateTime.UtcNow;
                    existingProxy.LastSuccess = DateTime.UtcNow;
                    existingProxy.IsActive = true;
                }
            }
        }

        public int Count => _proxies.Count;
        public int ActiveCount => _proxies.Count(p => p.IsActive);
    }
}