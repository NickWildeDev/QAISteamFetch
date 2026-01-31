using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services
{
    public class ProxyHealthMonitor
    {
        private readonly ProxyPool _proxyPool;
        private readonly ILogger<ProxyHealthMonitor> _logger;
        private readonly IConfiguration _configuration;
        private readonly Timer? _healthCheckTimer;

        public ProxyHealthMonitor(ProxyPool proxyPool, ILogger<ProxyHealthMonitor> logger, IConfiguration configuration)
        {
            _proxyPool = proxyPool;
            _logger = logger;
            _configuration = configuration;

            var healthCheckIntervalSeconds = _configuration.GetValue<int>("Proxy:HealthCheckIntervalSeconds", 300);
            if (healthCheckIntervalSeconds > 0)
            {
                _healthCheckTimer = new Timer(CheckProxyHealth, null, 
                    TimeSpan.Zero, 
                    TimeSpan.FromSeconds(healthCheckIntervalSeconds));
            }
        }

        private async void CheckProxyHealth(object? state)
        {
            try
            {
                _logger.LogDebug("Starting proxy health check");

                var proxies = _proxyPool.GetAllProxies().ToList();
                var totalProxies = proxies.Count;
                var activeProxies = proxies.Count(p => p.IsActive);
                
                _logger.LogInformation("Proxy health check: {ActiveCount}/{TotalCount} active proxies", 
                    activeProxies, totalProxies);

                // Reset failure counts periodically for active proxies to allow recovery
                foreach (var proxy in proxies.Where(p => p.IsActive))
                {
                    // If a proxy has been successful recently, reset its failure count
                    if (proxy.LastSuccess.HasValue && 
                        DateTime.UtcNow.Subtract(proxy.LastSuccess.Value).TotalMinutes < 60)
                    {
                        proxy.FailureCount = Math.Max(0, proxy.FailureCount - 1);
                    }
                }

                // Optionally, implement actual connectivity tests here
                // For now, we just log statistics
                var stats = proxies
                    .GroupBy(p => p.IsActive)
                    .Select(g => new { Status = g.Key ? "Active" : "Inactive", Count = g.Count() })
                    .ToList();

                foreach (var stat in stats)
                {
                    _logger.LogDebug("Proxy status: {Status} - {Count} proxies", stat.Status, stat.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during proxy health check");
            }
        }

        public void StartMonitoring()
        {
            _logger.LogInformation("Proxy health monitoring started");
        }

        public void StopMonitoring()
        {
            _healthCheckTimer?.Dispose();
            _logger.LogInformation("Proxy health monitoring stopped");
        }

        public Dictionary<string, object> GetProxyStatistics()
        {
            var proxies = _proxyPool.GetAllProxies().ToList();
            
            return new Dictionary<string, object>
            {
                ["total_proxies"] = proxies.Count,
                ["active_proxies"] = proxies.Count(p => p.IsActive),
                ["inactive_proxies"] = proxies.Count(p => !p.IsActive),
                ["avg_failure_count"] = proxies.Any() ? proxies.Average(p => p.FailureCount) : 0,
                ["last_health_check"] = DateTime.UtcNow
            };
        }
    }
}