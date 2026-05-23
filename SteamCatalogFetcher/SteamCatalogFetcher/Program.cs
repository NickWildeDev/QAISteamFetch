using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using SteamCatalogFetcher.Services;
using SteamCatalogFetcher.Services.Proxy;
using SteamCatalogFetcher.Services.Database;
using SteamCatalogFetcher.Services.Api;

namespace SteamCatalogFetcher
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Configure Serilog
            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(new ConfigurationBuilder()
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
                    .Build())
                .Enrich.FromLogContext()
                .CreateLogger();

            try
            {
                Log.Information("Starting up Steam Catalog Fetcher");
                
                var builder = Host.CreateApplicationBuilder(args);
                
                // Add logging
                builder.Logging.ClearProviders();
                builder.Host.UseSerilog();
                
                // Register services
                builder.Services.AddHttpClient();
                builder.Services.AddSingleton<IProxyPool, ProxyPool>();
                builder.Services.AddSingleton<IProxyRotator, ProxyRotator>();
                builder.Services.AddSingleton<IProxyHealthMonitor, ProxyHealthMonitor>();
                builder.Services.AddSingleton<IDatabaseRepository, DatabaseRepository>();
                builder.Services.AddSingleton<ILocalizationService, LocalizationService>();
                builder.Services.AddSingleton<ISteamApiClient, SteamApiClient>();
                builder.Services.AddSingleton<AppProcessor>();
                builder.Services.AddHostedService<Worker>();

                var host = builder.Build();
                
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
    }
}