using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Proxy
{
    public class ProxyHealthMonitor : IProxyHealthMonitor
    {
        private readonly ILogger<ProxyHealthMonitor> _logger;
        private readonly IProxyPool _proxyPool;
        private readonly ProxyConfig _config;
        private Timer? _healthCheckTimer;
        private bool _isMonitoring = false;

        public ProxyHealthMonitor(ILogger<ProxyHealthMonitor> logger, IProxyPool proxyPool, IOptions<ProxyConfig> config)
        {
            _logger = logger;
            _proxyPool = proxyPool;
            _config = config.Value;
        }

        public async Task StartMonitoringAsync()
        {
            if (_isMonitoring)
            {
                _logger.LogWarning("Proxy health monitoring is already running");
                return;
            }

            _logger.LogInformation("Starting proxy health monitoring every {interval}s", _config.HealthCheckIntervalSeconds);
            _isMonitoring = true;

            // Run initial health check
            await PerformHealthCheckAsync();

            // Set up periodic health checks
            _healthCheckTimer = new Timer(async _ => await PerformHealthCheckAsync(), 
                null, 
                TimeSpan.FromSeconds(_config.HealthCheckIntervalSeconds),
                TimeSpan.FromSeconds(_config.HealthCheckIntervalSeconds));
        }

        private async Task PerformHealthCheckAsync()
        {
            if (!_isMonitoring) return;

            try
            {
                var proxies = await _proxyPool.GetActiveProxiesAsync();
                _logger.LogDebug("Performing health check on {count} active proxies", proxies.Count());

                var tasks = new List<Task>();
                foreach (var proxy in proxies)
                {
                    tasks.Add(Task.Run(async () =>
                    {
                        try
                        {
                            var isValid = await _proxyPool.ValidateProxyAsync(proxy);
                            
                            if (!isValid)
                            {
                                _logger.LogWarning("Proxy {host}:{port} failed health check", proxy.Host, proxy.Port);
                                await _proxyPool.MarkProxyFailureAsync(proxy.Id);
                            }
                            else
                            {
                                _logger.LogDebug("Proxy {host}:{port} passed health check", proxy.Host, proxy.Port);
                                await _proxyPool.MarkProxySuccessAsync(proxy.Id);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error during health check for proxy {host}:{port}", proxy.Host, proxy.Port);
                            await _proxyPool.MarkProxyFailureAsync(proxy.Id);
                        }
                    }));
                }

                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during proxy health check");
            }
        }

        public async Task StopMonitoringAsync()
        {
            _logger.LogInformation("Stopping proxy health monitoring");
            _isMonitoring = false;
            
            if (_healthCheckTimer != null)
            {
                await _healthCheckTimer.DisposeAsync();
                _healthCheckTimer = null;
            }
        }

        public async Task<bool> IsHealthyAsync()
        {
            var activeProxies = await _proxyPool.GetActiveProxiesAsync();
            return activeProxies.Any() || !_config.Enabled; // Healthy if we have proxies or if proxy is disabled
        }
    }
}