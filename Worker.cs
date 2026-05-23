using SteamCatalogFetcher.Services;
using SteamCatalogFetcher.Models;
using Serilog;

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
            _logger.LogInformation("Worker starting at: {Time}", DateTimeOffset.Now);

            try
            {
                using var scope = _serviceProvider.CreateScope();
                
                var appProcessor = scope.ServiceProvider.GetRequiredService<IAppProcessor>();
                var steamApiClient = scope.ServiceProvider.GetRequiredService<ISteamApiClient>();
                var databaseRepository = scope.ServiceProvider.GetRequiredService<IDatabaseRepository>();

                // Initialize the database
                _logger.LogInformation("Initializing database...");
                await databaseRepository.InitializeDatabaseAsync();

                // Get the app list
                _logger.LogInformation("Fetching Steam app list...");
                var apps = await steamApiClient.GetAppListAsync(stoppingToken);

                if (apps == null || !apps.Any())
                {
                    _logger.LogWarning("No apps retrieved from Steam API");
                    return;
                }

                _logger.LogInformation("Found {Count} apps to process", apps.Count);

                // Process apps in batches to manage memory and respect API limits
                var batchSize = 20; // Configurable
                for (int i = 0; i < apps.Count; i += batchSize)
                {
                    if (stoppingToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("Cancellation requested, stopping processing");
                        break;
                    }

                    var batch = apps.Skip(i).Take(batchSize).ToList();
                    _logger.LogInformation("Processing batch {BatchNumber}/{TotalBatches} ({StartIndex}-{EndIndex})", 
                        (i / batchSize) + 1, 
                        (int)Math.Ceiling((double)apps.Count / batchSize),
                        i + 1, 
                        Math.Min(i + batchSize, apps.Count));

                    var tasks = new List<Task>();
                    foreach (var app in batch)
                    {
                        if (stoppingToken.IsCancellationRequested)
                            break;

                        // Process each app asynchronously
                        var task = appProcessor.ProcessAppAsync(app, stoppingToken);
                        tasks.Add(task);

                        // Respect request delay between requests
                        await Task.Delay(200, stoppingToken); // Configurable
                    }

                    // Wait for all tasks in the batch to complete
                    await Task.WhenAll(tasks);

                    _logger.LogInformation("Completed batch {BatchNumber}/{TotalBatches}", 
                        (i / batchSize) + 1, 
                        (int)Math.Ceiling((double)apps.Count / batchSize));
                }

                _logger.LogInformation("Worker finished processing at: {Time}", DateTimeOffset.Now);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while executing the worker");
                throw;
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Worker is stopping.");
            await base.StopAsync(cancellationToken);
        }
    }
}