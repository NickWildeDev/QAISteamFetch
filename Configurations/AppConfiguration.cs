using System.Text.Json.Serialization;

namespace SteamCatalogFetcher.Configurations
{
    public class SteamApiConfiguration
    {
        public const string SectionName = "SteamApi";
        
        public string BaseUrl { get; set; } = "https://api.steampowered.com";
        public string StoreBaseUrl { get; set; } = "https://store.steampowered.com";
        public List<string> Languages { get; set; } = new List<string>
        {
            "english", "russian", "simplified_chinese", "japanese", 
            "german", "french", "spanish", "brazilian"
        };
        public int RequestDelayMs { get; set; } = 200;
        public int BatchSize { get; set; } = 20;
        public int MaxRetries { get; set; } = 3;
        public int TimeoutSeconds { get; set; } = 30;
    }

    public class ProxyConfiguration
    {
        public const string SectionName = "Proxy";
        
        public bool Enabled { get; set; } = true;
        public string RotationStrategy { get; set; } = "roundrobin";
        public int MaxFailuresBeforeBan { get; set; } = 3;
        public int BanDurationMinutes { get; set; } = 60;
        public int HealthCheckIntervalSeconds { get; set; } = 300;
        public string ProxyListPath { get; set; } = "proxies.txt";
        public bool UseSystemProxy { get; set; } = false;
    }
}