using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Serilog;
using SteamCatalogFetcher.Services;
using SteamCatalogFetcher.Configurations;

namespace SteamCatalogFetcher
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Configure Serilog early
            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(new ConfigurationBuilder()
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
                    .Build())
                .Enrich.FromLogContext()
                .WriteTo.Console(outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateBootstrapLogger();

            try
            {
                Log.Information("Starting up");

                var host = CreateHostBuilder(args).Build();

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
                .ConfigureServices((hostContext, services) =>
                {
                    // Configuration
                    services.Configure<SteamApiConfiguration>(
                        hostContext.Configuration.GetSection(SteamApiConfiguration.SectionName));
                    services.Configure<ProxyConfiguration>(
                        hostContext.Configuration.GetSection(ProxyConfiguration.SectionName));

                    // Load configuration instances
                    var steamConfig = hostContext.Configuration.GetSection(SteamApiConfiguration.SectionName)
                        .Get<SteamApiConfiguration>() ?? new SteamApiConfiguration();
                    var proxyConfig = hostContext.Configuration.GetSection(ProxyConfiguration.SectionName)
                        .Get<ProxyConfiguration>() ?? new ProxyConfiguration();

                    // Register configurations as singleton
                    services.AddSingleton(steamConfig);
                    services.AddSingleton(proxyConfig);

                    // Database repository
                    var connectionString = hostContext.Configuration.GetConnectionString("Postgres");
                    services.AddSingleton<IDatabaseRepository>(provider => 
                        new DatabaseRepository(connectionString!, Log.Logger));

                    // Proxy services
                    services.AddSingleton<ProxyPool>(provider => new ProxyPool(Log.Logger));
                    services.AddSingleton<IProxyRotator>(provider => 
                    {
                        var proxyPool = provider.GetRequiredService<ProxyPool>();
                        var proxyConfig = provider.GetRequiredService<ProxyConfiguration>();
                        return new ProxyRotator(proxyPool, Log.Logger, proxyConfig.RotationStrategy);
                    });

                    // HTTP Client with proxy middleware
                    services.AddHttpClient<ISteamApiClient, SteamApiClient>(client =>
                    {
                        client.Timeout = TimeSpan.FromSeconds(steamConfig.TimeoutSeconds);
                        client.DefaultRequestHeaders.Add("User-Agent", 
                            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                    })
                    .AddHttpMessageHandler(provider =>
                    {
                        var proxyRotator = provider.GetRequiredService<IProxyRotator>();
                        return new ProxyMiddleware(proxyRotator, Log.Logger);
                    });

                    // Other services
                    services.AddScoped<ISteamApiClient, SteamApiClient>();
                    services.AddScoped<ILocalizationService, LocalizationService>();
                    services.AddScoped<IAppProcessor, AppProcessor>();

                    // Background service
                    services.AddHostedService<Worker>();
                })
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                })
                .UseSerilog();
    }
}