using SteamCatalogFetcher.Models;
using SteamCatalogFetcher.Configurations;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public interface IProxyHealthMonitor
    {
        Task StartMonitoringAsync();
        Task<bool> ValidateProxyAsync(Proxy proxy);
        void StopMonitoring();
    }

    public class ProxyHealthMonitor : IProxyHealthMonitor
    {
        private readonly ProxyPool _proxyPool;
        private readonly ILogger _logger;
        private readonly ProxyConfiguration _config;
        private Timer? _healthCheckTimer;
        private bool _isMonitoring;

        public ProxyHealthMonitor(ProxyPool proxyPool, ILogger logger, ProxyConfiguration config)
        {
            _proxyPool = proxyPool;
            _logger = logger;
            _config = config;
        }

        public async Task StartMonitoringAsync()
        {
            if (_isMonitoring)
                return;

            _isMonitoring = true;
            _logger.Information("Starting proxy health monitoring");

            // Load proxies from file if configured
            if (!string.IsNullOrEmpty(_config.ProxyListPath))
            {
                await _proxyPool.LoadProxiesFromFile(_config.ProxyListPath);
                _logger.Information("Loaded {Count} proxies from {Path}", _proxyPool.Count, _config.ProxyListPath);
            }

            // Set up periodic health checks
            _healthCheckTimer = new Timer(async _ => await PerformHealthCheckAsync(),
                null,
                TimeSpan.Zero,
                TimeSpan.FromSeconds(_config.HealthCheckIntervalSeconds));
        }

        private async Task PerformHealthCheckAsync()
        {
            if (!_isMonitoring)
                return;

            var allProxies = _proxyPool.GetActiveProxies();
            _logger.Debug("Performing health check on {Count} active proxies", allProxies.Count);

            var tasks = allProxies.Select(async proxy =>
            {
                try
                {
                    var isValid = await ValidateProxyAsync(proxy);
                    if (!isValid)
                    {
                        _proxyPool.MarkProxyFailure(proxy);
                        _logger.Warning("Proxy {Host}:{Port} failed health check", proxy.Host, proxy.Port);
                    }
                    else
                    {
                        _logger.Debug("Proxy {Host}:{Port} passed health check", proxy.Host, proxy.Port);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error during health check for proxy {Host}:{Port}", proxy.Host, proxy.Port);
                    _proxyPool.MarkProxyFailure(proxy);
                }
            });

            await Task.WhenAll(tasks);
        }

        public async Task<bool> ValidateProxyAsync(Proxy proxy)
        {
            try
            {
                // Create a simple HTTP client with the specific proxy to test it
                var handler = new HttpClientHandler();
                
                var webProxy = new WebProxy($"http://{proxy.Host}:{proxy.Port}");
                if (!string.IsNullOrEmpty(proxy.Username) && !string.IsNullOrEmpty(proxy.Password))
                {
                    webProxy.Credentials = new NetworkCredential(proxy.Username, proxy.Password);
                }
                
                handler.Proxy = webProxy;
                handler.UseProxy = true;
                
                using var client = new HttpClient(handler);
                client.Timeout = TimeSpan.FromSeconds(10); // Short timeout for validation
                
                // Test the proxy by making a simple request
                var response = await client.GetAsync("https://httpbin.org/ip", CancellationToken.None);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Proxy {Host}:{Port} validation failed", proxy.Host, proxy.Port);
                return false;
            }
        }

        public void StopMonitoring()
        {
            _isMonitoring = false;
            _healthCheckTimer?.Dispose();
            _logger.Information("Stopped proxy health monitoring");
        }
    }
}