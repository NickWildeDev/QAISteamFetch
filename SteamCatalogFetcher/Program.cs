using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using SteamCatalogFetcher.Services;

namespace SteamCatalogFetcher
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = Host.CreateDefaultBuilder(args);
            
            // Configure Serilog
            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(builder.Configuration)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
                .CreateLogger();

            try
            {
                Log.Information("Starting up Steam Catalog Fetcher");
                CreateHostBuilder(args).Build().Run();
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
                .UseSerilog()
                .ConfigureServices((hostContext, services) =>
                {
                    var configuration = hostContext.Configuration;

                    // Register services
                    services.AddSingleton<ProxyPool>();
                    services.AddSingleton<ProxyRotator>();
                    services.AddSingleton<ProxyHealthMonitor>();
                    services.AddScoped<DatabaseRepository>();
                    
                    // Configure HttpClient with proxy middleware
                    services.AddHttpClient<SteamApiClient>(client =>
                    {
                        client.DefaultRequestHeaders.Add("User-Agent", 
                            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");
                        client.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int>("SteamApi:TimeoutSeconds", 30));
                    })
                    .AddHttpMessageHandler<ProxyMiddleware>();

                    services.AddScoped<SteamApiClient>();
                    services.AddScoped<LocalizationService>();
                    services.AddScoped<AppProcessor>();
                    services.AddTransient<ProxyMiddleware>();

                    services.AddHostedService<Worker>();
                });
    }
}