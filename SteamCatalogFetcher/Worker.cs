using SteamCatalogFetcher.Services;

namespace SteamCatalogFetcher
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IServiceProvider _serviceProvider;

        public Worker(ILogger<Worker> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Worker service started at {Time}", DateTimeOffset.Now);

            try
            {
                using var scope = _serviceProvider.CreateScope();
                
                var databaseRepository = scope.ServiceProvider.GetRequiredService<DatabaseRepository>();
                var proxyPool = scope.ServiceProvider.GetRequiredService<ProxyPool>();
                var proxyHealthMonitor = scope.ServiceProvider.GetRequiredService<ProxyHealthMonitor>();
                var steamApiClient = scope.ServiceProvider.GetRequiredService<SteamApiClient>();
                var localizationService = scope.ServiceProvider.GetRequiredService<LocalizationService>();
                var appProcessor = scope.ServiceProvider.GetRequiredService<AppProcessor>();

                // Initialize database
                await databaseRepository.InitializeDatabaseAsync();

                // Load proxies if enabled
                var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                var useProxy = configuration.GetValue<bool>("Proxy:Enabled", true);
                
                if (useProxy)
                {
                    var proxyListPath = configuration.GetValue<string>("Proxy:ProxyListPath", "proxies.txt");
                    proxyPool.LoadProxiesFromFile(proxyListPath);
                    
                    _logger.LogInformation("Proxy pool initialized with {ActiveCount}/{TotalCount} active/total proxies", 
                        proxyPool.GetActiveProxyCount(), proxyPool.GetTotalProxyCount());
                    
                    // Start proxy health monitoring
                    proxyHealthMonitor.StartMonitoring();
                }

                // Fetch the app list
                var apps = await steamApiClient.GetAppListAsync(stoppingToken);
                
                if (apps == null || !apps.Any())
                {
                    _logger.LogError("Failed to fetch app list or app list is empty");
                    return;
                }

                // Process apps
                await appProcessor.ProcessAppsAsync(apps, stoppingToken);

                _logger.LogInformation("Worker service completed processing at {Time}", DateTimeOffset.Now);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Worker service was cancelled at {Time}", DateTimeOffset.Now);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while executing the worker service");
                throw;
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Worker service is stopping at {Time}", DateTimeOffset.Now);
            await base.StopAsync(cancellationToken);
        }
    }
}