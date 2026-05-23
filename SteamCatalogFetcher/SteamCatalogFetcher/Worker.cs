using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SteamCatalogFetcher.Services;

namespace SteamCatalogFetcher
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly AppProcessor _appProcessor;

        public Worker(ILogger<Worker> logger, AppProcessor appProcessor)
        {
            _logger = logger;
            _appProcessor = appProcessor;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Worker starting at: {time}", DateTimeOffset.Now);

            try
            {
                await _appProcessor.ProcessSteamCatalogAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing Steam catalog");
                throw;
            }
            finally
            {
                _logger.LogInformation("Worker finished at: {time}", DateTimeOffset.Now);
            }
        }
    }
}