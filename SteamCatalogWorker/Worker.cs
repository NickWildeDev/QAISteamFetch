using SteamCatalogWorker.Configuration;
using SteamCatalogWorker.Services;

namespace SteamCatalogWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly AppSettings _settings;

    public Worker(
        ILogger<Worker> logger,
        IServiceProvider serviceProvider,
        AppSettings settings)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _settings = settings;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Steam Catalog Worker starting at {Time}", DateTimeOffset.Now);
        _logger.LogInformation("Configuration: {Languages} languages, Proxy enabled: {ProxyEnabled}",
            string.Join(", ", _settings.SteamApi.Languages),
            _settings.Proxy.Enabled);

        try
        {
            // Initialize database schema
            using var scope = _serviceProvider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IDatabaseRepository>();
            
            _logger.LogInformation("Initializing database schema...");
            await repository.InitializeSchemaAsync(stoppingToken);
            _logger.LogInformation("Database schema initialized");

            // Import proxies if enabled
            if (_settings.Proxy.Enabled)
            {
                var proxyImporter = scope.ServiceProvider.GetRequiredService<ProxyImporter>();
                var proxyPool = scope.ServiceProvider.GetRequiredService<ProxyPool>();
                
                var proxies = proxyImporter.ImportProxies();
                if (proxies.Any())
                {
                    proxyPool.AddProxies(proxies);
                    _logger.LogInformation("Loaded {Count} proxies into pool", proxies.Count);
                }
                else
                {
                    _logger.LogWarning("No proxies loaded - will use direct connection");
                }
            }

            // Process all apps
            var processor = scope.ServiceProvider.GetRequiredService<IAppProcessor>();
            await processor.ProcessAllAppsAsync(stoppingToken);

            _logger.LogInformation("Steam Catalog Worker completed at {Time}", DateTimeOffset.Now);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Steam Catalog Worker stopped gracefully at {Time}", DateTimeOffset.Now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Steam Catalog Worker encountered an error");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Steam Catalog Worker is shutting down...");
        await base.StopAsync(cancellationToken);
    }
}
