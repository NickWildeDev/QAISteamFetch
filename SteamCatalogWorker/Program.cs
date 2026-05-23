using Serilog;
using SteamCatalogWorker.Configuration;
using SteamCatalogWorker.Services;

namespace SteamCatalogWorker;

public class Program
{
    public static void Main(string[] args)
    {
        var host = CreateHostBuilder(args).Build();
        
        try
        {
            Log.Information("Starting Steam Catalog Worker");
            host.Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseSerilog((context, services, configuration) =>
            {
                var serilogConfig = context.Configuration.GetSection("Serilog");
                
                configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext()
                    .Enrich.WithMachineName()
                    .Enrich.WithEnvironmentName()
                    .WriteTo.Console(
                        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                    .WriteTo.File(
                        path: "logs/log-.txt",
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 30,
                        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}");
            })
            .ConfigureServices((hostContext, services) =>
            {
                // Bind configuration
                var appSettings = new AppSettings();
                hostContext.Configuration.Bind(appSettings);
                services.AddSingleton(appSettings);
                services.AddSingleton(appSettings.SteamApi);
                services.AddSingleton(appSettings.Proxy);
                
                // Register database repository
                services.AddScoped<IDatabaseRepository>(sp =>
                {
                    var connectionString = hostContext.Configuration.GetValue<string>("ConnectionStrings:Postgres")
                        ?? throw new InvalidOperationException("Postgres connection string not configured");
                    var logger = sp.GetRequiredService<ILogger<DatabaseRepository>>();
                    return new DatabaseRepository(connectionString, logger);
                });

                // Register proxy services
                services.AddSingleton<ProxyPool>();
                services.AddSingleton<ProxyRotator>();
                services.AddSingleton<ProxyImporter>();
                services.AddHostedService<ProxyHealthMonitor>();

                // Register Steam API client with HttpClient
                services.AddHttpClient<ISteamApiClient, SteamApiClient>((sp, client) =>
                {
                    var settings = sp.GetRequiredService<SteamApiSettings>();
                    client.BaseAddress = new Uri(settings.StoreBaseUrl);
                    client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
                    client.DefaultRequestHeaders.Add("User-Agent", "SteamCatalogWorker/1.0");
                });

                // Register other services
                services.AddScoped<ILocalizationService, LocalizationService>();
                services.AddScoped<IAppProcessor, AppProcessor>();

                // Register the main worker
                services.AddHostedService<Worker>();
            });
}

// Custom enrichers for Serilog
public static class SerilogEnrichers
{
    public static LoggerConfiguration WithMachineName(this LoggerEnrichmentConfiguration enrichment)
    {
        return enrichment.With(new MachineNameEnricher());
    }

    public static LoggerConfiguration WithEnvironmentName(this LoggerEnrichmentConfiguration enrichment)
    {
        return enrichment.With(new EnvironmentNameEnricher());
    }
}

public class MachineNameEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("MachineName", Environment.MachineName));
    }
}

public class EnvironmentNameEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") 
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") 
            ?? "Production";
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("Environment", environment));
    }
}
