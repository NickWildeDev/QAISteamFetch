using System.IO;
using System.Text.RegularExpressions;
using SteamCatalogWorker.Configuration;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Services;

public partial class ProxyHealthMonitor : BackgroundService
{
    private readonly ProxyPool _proxyPool;
    private readonly ProxySettings _settings;
    private readonly ILogger<ProxyHealthMonitor> _logger;
    private readonly IServiceProvider _serviceProvider;
    private TimeSpan _healthCheckInterval;

    public ProxyHealthMonitor(
        ProxyPool proxyPool,
        ProxySettings settings,
        ILogger<ProxyHealthMonitor> logger,
        IServiceProvider serviceProvider)
    {
        _proxyPool = proxyPool;
        _settings = settings;
        _logger = logger;
        _serviceProvider = serviceProvider;
        _healthCheckInterval = TimeSpan.FromSeconds(_settings.HealthCheckIntervalSeconds);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Proxy health monitor started with interval {Interval}s", 
            _settings.HealthCheckIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunHealthChecks(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during proxy health check");
            }

            try
            {
                await Task.Delay(_healthCheckInterval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Proxy health monitor stopped");
    }

    private async Task RunHealthChecks(CancellationToken stoppingToken)
    {
        var proxies = _proxyPool.GetAllProxies().ToList();
        
        if (!proxies.Any())
        {
            _logger.LogDebug("No proxies to check");
            return;
        }

        _logger.LogInformation("Running health check on {Count} proxies", proxies.Count);

        using var httpClientFactory = new HttpClientFactory();
        
        foreach (var proxy in proxies)
        {
            if (stoppingToken.IsCancellationRequested)
                break;

            if (!proxy.IsActive)
                continue;

            try
            {
                using var client = CreateHttpClient(proxy);
                client.Timeout = TimeSpan.FromSeconds(10);

                var response = await client.GetAsync("https://api.steampowered.com/ISteamApps/GetAppList/v2/", stoppingToken);
                
                if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.OK)
                {
                    _proxyPool.MarkSuccess(proxy.Id);
                    _logger.LogDebug("Proxy {Host}:{Port} is healthy", proxy.Host, proxy.Port);
                }
                else
                {
                    _proxyPool.MarkFailure(proxy.Id);
                    _logger.LogWarning("Proxy {Host}:{Port} returned status {Status}", 
                        proxy.Host, proxy.Port, response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _proxyPool.MarkFailure(proxy.Id);
                _logger.LogDebug(ex, "Proxy {Host}:{Port} health check failed", proxy.Host, proxy.Port);
            }

            await Task.Delay(500, stoppingToken);
        }

        var stats = _proxyPool.GetStatistics();
        _logger.LogInformation("Proxy statistics - Total: {Total}, Active: {Active}, Banned: {Banned}, Success Rate: {Rate:F1}%",
            stats.Total, stats.Active, stats.Banned, stats.SuccessRate);
    }

    private HttpClient CreateHttpClient(ProxyInfo proxy)
    {
        var handler = new HttpClientHandler();
        
        var address = $"{proxy.Protocol}://{proxy.Host}:{proxy.Port}";
        handler.Proxy = new System.Net.WebProxy(address, false);
        handler.UseProxy = true;

        if (!string.IsNullOrEmpty(proxy.Username) && !string.IsNullOrEmpty(proxy.Password))
        {
            handler.Proxy.Credentials = new System.Net.NetworkCredential(proxy.Username, proxy.Password);
        }

        return new HttpClient(handler);
    }
}

public class ProxyImporter
{
    private readonly ProxySettings _settings;
    private readonly ILogger<ProxyImporter> _logger;
    private readonly string _basePath;

    public ProxyImporter(ProxySettings settings, ILogger<ProxyImporter> logger, IHostEnvironment environment)
    {
        _settings = settings;
        _logger = logger;
        _basePath = environment.ContentRootPath;
    }

    public List<ProxyInfo> ImportProxies()
    {
        var proxies = new List<ProxyInfo>();
        var proxyFile = Path.Combine(_basePath, _settings.ProxyListPath);

        if (!File.Exists(proxyFile))
        {
            _logger.LogWarning("Proxy file not found at {Path}", proxyFile);
            return proxies;
        }

        try
        {
            var lines = File.ReadAllLines(proxyFile);
            long id = 1;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                var proxy = ParseProxyLine(line.Trim(), id++);
                if (proxy != null)
                {
                    proxies.Add(proxy);
                    _logger.LogDebug("Parsed proxy: {Host}:{Port} ({Protocol})", 
                        proxy.Host, proxy.Port, proxy.Protocol);
                }
            }

            _logger.LogInformation("Imported {Count} proxies from {Path}", proxies.Count, proxyFile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import proxies from {Path}", proxyFile);
        }

        return proxies;
    }

    private static ProxyInfo? ParseProxyLine(string line, long id)
    {
        // Formats supported:
        // host:port
        // host:port:username:password
        // protocol://host:port
        // protocol://host:port:username:password
        
        var parts = line.Split(':');
        
        if (parts.Length < 2)
            return null;

        var proxy = new ProxyInfo
        {
            Id = id,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        int currentIndex = 0;

        // Check if first part is protocol
        if (parts[0].Contains("//"))
        {
            var protocolPart = parts[0].Split("//");
            if (protocolPart.Length == 2 && IsValidProtocol(protocolPart[0]))
            {
                proxy.Protocol = protocolPart[0];
                currentIndex = 1;
            }
        }
        else if (IsValidProtocol(parts[0]))
        {
            proxy.Protocol = parts[0];
            currentIndex = 1;
        }

        // Parse host and port
        if (currentIndex + 1 >= parts.Length)
            return null;

        proxy.Host = parts[currentIndex];
        
        if (!int.TryParse(parts[currentIndex + 1], out var port))
            return null;
        
        proxy.Port = port;
        currentIndex += 2;

        // Parse credentials if present
        if (currentIndex + 1 < parts.Length)
        {
            proxy.Username = parts[currentIndex];
            proxy.Password = parts[currentIndex + 1];
        }

        return proxy;
    }

    [GeneratedRegex(@"^(http|https|socks4|socks5)$", RegexOptions.IgnoreCase)]
    private static partial Regex ProtocolRegex();

    private static bool IsValidProtocol(string protocol)
    {
        return ProtocolRegex().IsMatch(protocol.ToLower());
    }
}
