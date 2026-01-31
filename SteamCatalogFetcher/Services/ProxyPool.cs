using SteamCatalogFetcher.Models;
using System.Collections.Concurrent;

namespace SteamCatalogFetcher.Services
{
    public class ProxyPool
    {
        private readonly ConcurrentBag<Proxy> _proxies = new();
        private readonly ILogger<ProxyPool> _logger;
        private readonly IConfiguration _configuration;

        public ProxyPool(ILogger<ProxyPool> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public void LoadProxiesFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Proxy file {FilePath} does not exist. Skipping proxy loading.", filePath);
                return;
            }

            var lines = File.ReadAllLines(filePath);
            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();
                if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("#"))
                    continue;

                var proxy = ParseProxyLine(trimmedLine);
                if (proxy != null)
                {
                    _proxies.Add(proxy);
                    _logger.LogDebug("Loaded proxy: {Host}:{Port}", proxy.Host, proxy.Port);
                }
            }

            _logger.LogInformation("Loaded {Count} proxies from {FilePath}", _proxies.Count, filePath);
        }

        private Proxy? ParseProxyLine(string line)
        {
            try
            {
                // Format: host:port:user:pass or host:port
                var parts = line.Split(':');
                
                if (parts.Length == 2)
                {
                    // host:port format
                    return new Proxy
                    {
                        Host = parts[0],
                        Port = int.Parse(parts[1])
                    };
                }
                else if (parts.Length == 4)
                {
                    // host:port:user:pass format
                    return new Proxy
                    {
                        Host = parts[0],
                        Port = int.Parse(parts[1]),
                        Username = parts[2],
                        Password = parts[3]
                    };
                }
                else
                {
                    _logger.LogWarning("Invalid proxy format: {Line}", line);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing proxy line: {Line}", line);
                return null;
            }
        }

        public void AddProxy(Proxy proxy)
        {
            _proxies.Add(proxy);
        }

        public IEnumerable<Proxy> GetAllProxies()
        {
            return _proxies.ToList();
        }

        public Proxy? GetRandomActiveProxy()
        {
            var activeProxies = _proxies.Where(p => p.IsActive).ToList();
            if (!activeProxies.Any())
                return null;

            var random = new Random();
            return activeProxies[random.Next(activeProxies.Count)];
        }

        public void MarkProxySuccess(Proxy proxy)
        {
            proxy.LastSuccess = DateTime.UtcNow;
            proxy.FailureCount = 0;
            proxy.LastUsed = DateTime.UtcNow;
        }

        public void MarkProxyFailure(Proxy proxy)
        {
            proxy.FailureCount++;
            proxy.LastUsed = DateTime.UtcNow;
            
            var maxFailures = _configuration.GetValue<int>("Proxy:MaxFailuresBeforeBan", 3);
            if (proxy.FailureCount >= maxFailures)
            {
                proxy.IsActive = false;
                _logger.LogWarning("Proxy {Host}:{Port} marked as inactive due to {FailureCount} failures", 
                    proxy.Host, proxy.Port, proxy.FailureCount);
            }
        }

        public int GetActiveProxyCount()
        {
            return _proxies.Count(p => p.IsActive);
        }

        public int GetTotalProxyCount()
        {
            return _proxies.Count;
        }
    }
}