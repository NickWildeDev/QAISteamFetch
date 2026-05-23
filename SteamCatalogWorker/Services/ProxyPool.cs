using System.Collections.Concurrent;
using SteamCatalogWorker.Configuration;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Services;

public class ProxyPool
{
    private readonly ConcurrentQueue<ProxyInfo> _availableProxies = new();
    private readonly ConcurrentDictionary<long, ProxyInfo> _allProxies = new();
    private readonly ConcurrentDictionary<long, DateTime> _bannedUntil = new();
    private readonly ReaderWriterLockSlim _lock = new();
    private readonly ProxySettings _settings;
    private readonly ILogger<ProxyPool> _logger;

    public int TotalProxies => _allProxies.Count;
    public int AvailableProxies => _availableProxies.Count;
    public int BannedProxies => _bannedUntil.Count;

    public ProxyPool(ProxySettings settings, ILogger<ProxyPool> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public void AddProxy(ProxyInfo proxy)
    {
        _tryEnterWriteLock();
        try
        {
            _allProxies[proxy.Id] = proxy;
            if (proxy.IsActive && !IsBanned(proxy.Id))
            {
                _availableProxies.Enqueue(proxy);
            }
            _logger.LogDebug("Added proxy {Host}:{Port}", proxy.Host, proxy.Port);
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public void AddProxies(IEnumerable<ProxyInfo> proxies)
    {
        foreach (var proxy in proxies)
        {
            AddProxy(proxy);
        }
    }

    public bool TryGetProxy(out ProxyInfo? proxy)
    {
        proxy = null;
        
        if (!_settings.Enabled)
        {
            return false;
        }

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < 2000)
        {
            if (_availableProxies.TryDequeue(out var candidate))
            {
                if (!IsBanned(candidate.Id))
                {
                    proxy = candidate;
                    UpdateLastUsed(candidate.Id);
                    _availableProxies.Enqueue(candidate);
                    return true;
                }
            }
            
            Thread.Sleep(100);
        }

        return false;
    }

    public void MarkSuccess(long proxyId)
    {
        if (_allProxies.TryGetValue(proxyId, out var proxy))
        {
            proxy.LastSuccess = DateTime.UtcNow;
            proxy.FailureCount = 0;
            _bannedUntil.TryRemove(proxyId, out _);
        }
    }

    public void MarkFailure(long proxyId)
    {
        if (_allProxies.TryGetValue(proxyId, out var proxy))
        {
            proxy.FailureCount++;
            
            if (proxy.FailureCount >= _settings.MaxFailuresBeforeBan)
            {
                _bannedUntil[proxyId] = DateTime.UtcNow.AddMinutes(_settings.BanDurationMinutes);
                _logger.LogWarning("Proxy {Host}:{Port} banned until {BanUntil}", 
                    proxy.Host, proxy.Port, _bannedUntil[proxyId]);
            }
        }
    }

    private bool IsBanned(long proxyId)
    {
        if (_bannedUntil.TryGetValue(proxyId, out var banUntil))
        {
            if (DateTime.UtcNow >= banUntil)
            {
                _bannedUntil.TryRemove(proxyId, out _);
                return false;
            }
            return true;
        }
        return false;
    }

    private void UpdateLastUsed(long proxyId)
    {
        if (_allProxies.TryGetValue(proxyId, out var proxy))
        {
            proxy.LastUsed = DateTime.UtcNow;
        }
    }

    public IEnumerable<ProxyInfo> GetAllProxies() => _allProxies.Values;

    public ProxyStatistics GetStatistics()
    {
        var proxies = _allProxies.Values.ToList();
        return new ProxyStatistics
        {
            Total = proxies.Count,
            Active = proxies.Count(p => p.IsActive),
            Banned = _bannedUntil.Count,
            NeverUsed = proxies.Count(p => p.LastUsed == null),
            SuccessRate = proxies.Any() 
                ? (double)proxies.Count(p => p.LastSuccess != null) / proxies.Count * 100 
                : 0
        };
    }

    private void _tryEnterWriteLock()
    {
        int retries = 0;
        while (!_lock.TryEnterWriteLock(100))
        {
            if (++retries > 50) throw new TimeoutException("Could not acquire write lock");
        }
    }
}

public class ProxyStatistics
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Banned { get; set; }
    public int NeverUsed { get; set; }
    public double SuccessRate { get; set; }
}
