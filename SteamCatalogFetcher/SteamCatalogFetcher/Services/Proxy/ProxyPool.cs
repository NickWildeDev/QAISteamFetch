using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Proxy
{
    public class ProxyPool : IProxyPool
    {
        private readonly ILogger<ProxyPool> _logger;
        private readonly ProxyConfig _config;
        private readonly object _lock = new object();
        private readonly List<Proxy> _proxies = new List<Proxy>();
        private int _currentIndex = 0;

        public ProxyPool(ILogger<ProxyPool> logger, IOptions<ProxyConfig> config)
        {
            _logger = logger;
            _config = config.Value;
        }

        public async Task InitializeAsync()
        {
            _logger.LogInformation("Initializing proxy pool...");
            
            try
            {
                if (!string.IsNullOrEmpty(_config.ProxyListPath) && File.Exists(_config.ProxyListPath))
                {
                    await LoadProxiesFromFileAsync(_config.ProxyListPath);
                }
                
                if (_proxies.Count == 0)
                {
                    _logger.LogWarning("No proxies loaded from file. Using direct connections.");
                }
                else
                {
                    _logger.LogInformation("Loaded {count} proxies from {path}", _proxies.Count, _config.ProxyListPath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize proxy pool");
                throw;
            }
        }

        private async Task LoadProxiesFromFileAsync(string filePath)
        {
            var lines = await File.ReadAllLinesAsync(filePath);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                var proxy = ParseProxyLine(line.Trim());
                if (proxy != null)
                {
                    lock (_lock)
                    {
                        _proxies.Add(proxy);
                    }
                }
            }
        }

        private Proxy? ParseProxyLine(string line)
        {
            try
            {
                // Format: host:port:user:pass or host:port
                var parts = line.Split(':');
                if (parts.Length >= 2)
                {
                    var proxy = new Proxy
                    {
                        Host = parts[0],
                        Port = int.Parse(parts[1]),
                        Protocol = "http" // default
                    };

                    if (parts.Length >= 4)
                    {
                        proxy.Username = parts[2];
                        proxy.Password = parts[3];
                    }

                    return proxy;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse proxy line: {line}", line);
            }

            return null;
        }

        public async Task<Proxy?> GetNextProxyAsync()
        {
            lock (_lock)
            {
                if (_proxies.Count == 0)
                {
                    return null; // Return null to indicate direct connection
                }

                // Find next active proxy
                for (int i = 0; i < _proxies.Count; i++)
                {
                    var index = (_currentIndex + i) % _proxies.Count;
                    var proxy = _proxies[index];

                    if (proxy.IsActive && ShouldUseProxy(proxy))
                    {
                        _currentIndex = (index + 1) % _proxies.Count; // Move to next for round-robin
                        return proxy;
                    }
                }

                return null; // No active proxies available
            }
        }

        private bool ShouldUseProxy(Proxy proxy)
        {
            // Check if proxy is banned due to too many failures
            if (proxy.FailureCount >= _config.MaxFailuresBeforeBan)
            {
                var banExpiry = proxy.LastUsed?.AddMinutes(_config.BanDurationMinutes);
                return banExpiry <= DateTime.UtcNow;
            }

            return true;
        }

        public async Task MarkProxySuccessAsync(long proxyId)
        {
            var proxy = _proxies.FirstOrDefault(p => p.Id == proxyId);
            if (proxy != null)
            {
                proxy.LastSuccess = DateTime.UtcNow;
                proxy.FailureCount = Math.Max(0, proxy.FailureCount - 1); // Reduce failure count on success
                proxy.LastUsed = DateTime.UtcNow;
            }
        }

        public async Task MarkProxyFailureAsync(long proxyId)
        {
            var proxy = _proxies.FirstOrDefault(p => p.Id == proxyId);
            if (proxy != null)
            {
                proxy.FailureCount++;
                proxy.LastUsed = DateTime.UtcNow;
                
                // Mark as inactive if too many failures
                if (proxy.FailureCount >= _config.MaxFailuresBeforeBan)
                {
                    proxy.IsActive = false;
                    _logger.LogWarning("Proxy {host}:{port} marked as inactive due to {failures} failures", 
                        proxy.Host, proxy.Port, proxy.FailureCount);
                }
            }
        }

        public async Task<bool> ValidateProxyAsync(Proxy proxy)
        {
            try
            {
                using var httpClientHandler = new HttpClientHandler();
                
                if (!string.IsNullOrEmpty(proxy.Host) && proxy.Port > 0)
                {
                    var webProxy = new WebProxy();
                    
                    if (proxy.Protocol?.ToLower().Contains("socks") == true)
                    {
                        // For simplicity, treat all as HTTP proxy in this implementation
                        // In a real implementation, you'd use a SOCKS library
                        webProxy.Address = new Uri($"http://{proxy.Host}:{proxy.Port}");
                    }
                    else
                    {
                        webProxy.Address = new Uri($"http://{proxy.Host}:{proxy.Port}");
                    }
                    
                    if (!string.IsNullOrEmpty(proxy.Username) && !string.IsNullOrEmpty(proxy.Password))
                    {
                        webProxy.Credentials = new NetworkCredential(proxy.Username, proxy.Password);
                    }
                    
                    httpClientHandler.Proxy = webProxy;
                }

                using var httpClient = new HttpClient(httpClientHandler)
                {
                    Timeout = TimeSpan.FromSeconds(10) // Short timeout for validation
                };

                // Test the proxy by making a simple request
                var response = await httpClient.GetAsync("https://httpbin.org/ip");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Proxy validation failed for {host}:{port}", proxy.Host, proxy.Port);
                return false;
            }
        }

        public async Task<IEnumerable<Proxy>> GetActiveProxiesAsync()
        {
            lock (_lock)
            {
                return _proxies.Where(p => p.IsActive).ToList();
            }
        }
    }
}