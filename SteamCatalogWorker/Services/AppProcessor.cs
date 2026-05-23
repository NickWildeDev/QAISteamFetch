using SteamCatalogWorker.Configuration;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Services;

public interface IAppProcessor
{
    Task ProcessAllAppsAsync(CancellationToken cancellationToken);
}

public class AppProcessor : IAppProcessor
{
    private readonly ISteamApiClient _steamClient;
    private readonly ILocalizationService _localizationService;
    private readonly IDatabaseRepository _repository;
    private readonly SteamApiSettings _settings;
    private readonly ILogger<AppProcessor> _logger;

    public AppProcessor(
        ISteamApiClient steamClient,
        ILocalizationService localizationService,
        IDatabaseRepository repository,
        SteamApiSettings settings,
        ILogger<AppProcessor> logger)
    {
        _steamClient = steamClient;
        _localizationService = localizationService;
        _repository = repository;
        _settings = settings;
        _logger = logger;
    }

    public async Task ProcessAllAppsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting app processing");

        // Fetch complete app list
        var apps = await _steamClient.GetAppListAsync(cancellationToken);
        
        if (!apps.Any())
        {
            _logger.LogWarning("No apps retrieved from Steam API");
            return;
        }

        _logger.LogInformation("Processing {TotalApps} apps across {Languages} languages", 
            apps.Count, _settings.Languages.Count);

        int processedCount = 0;
        int successCount = 0;
        int skipCount = 0;
        var languageBreakdown = new Dictionary<string, int>();

        foreach (var language in _settings.Languages)
        {
            languageBreakdown[language] = 0;
        }

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Process apps in batches for better memory management
        var batchSize = _settings.BatchSize;
        
        for (int i = 0; i < apps.Count; i += batchSize)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation("Processing cancelled at app {Index}/{Total}", i, apps.Count);
                break;
            }

            var batch = apps.Skip(i).Take(batchSize).ToList();
            
            foreach (var app in batch)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    processedCount++;

                    // Check if app already exists (for main data)
                    var appExists = await _repository.AppExistsAsync(app.Appid, cancellationToken);
                    
                    // Process all languages for this app
                    await _localizationService.ProcessAppAsync(app.Appid, _settings.Languages, cancellationToken);

                    // Check how many languages were actually saved
                    foreach (var language in _settings.Languages)
                    {
                        if (await _repository.LocalizationExistsAsync(app.Appid, language, cancellationToken))
                        {
                            successCount++;
                            languageBreakdown[language]++;
                        }
                        else
                        {
                            skipCount++;
                        }
                    }

                    // Progress logging every 50 apps
                    if (processedCount % 50 == 0)
                    {
                        var elapsed = stopwatch.Elapsed;
                        var rate = processedCount / elapsed.TotalMinutes;
                        
                        _logger.LogInformation(
                            "Progress: {Processed}/{Total} apps ({Percent:F1}%) - " +
                            "Success: {Success}, Skipped: {Skip} - " +
                            "Rate: {Rate:F1} apps/min - ETA: {Eta}",
                            processedCount, apps.Count,
                            (double)processedCount / apps.Count * 100,
                            successCount, skipCount,
                            rate,
                            TimeSpan.FromMinutes((apps.Count - processedCount) / rate));

                        // Log language breakdown
                        foreach (var lang in languageBreakdown)
                        {
                            _logger.LogDebug("  {Language}: {Count} localizations", lang.Key, lang.Value);
                        }
                    }

                    // Small delay between apps to avoid rate limiting
                    await Task.Delay(_settings.RequestDelayMs / 2, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing app {AppId} ({AppName})", app.Appid, app.Name);
                }
            }
        }

        stopwatch.Stop();
        
        _logger.LogInformation(
            "Processing complete! Total: {Total}, Processed: {Processed}, Success: {Success}, Skipped: {Skip}",
            apps.Count, processedCount, successCount, skipCount);
        
        _logger.LogInformation("Total time: {Elapsed}", stopwatch.Elapsed);

        // Log final statistics
        var (totalApps, processedApps) = await _repository.GetProgressAsync(cancellationToken);
        _logger.LogInformation("Database status: {TotalApps} apps, {ProcessedApps} with localizations", 
            totalApps, processedApps);
    }
}
