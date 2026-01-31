namespace SteamCatalogFetcher.Models
{
    public class Proxy
    {
        public long Id { get; set; }
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string Protocol { get; set; } = "http"; // http, https, socks4, socks5
        public bool IsActive { get; set; } = true;
        public DateTime? LastUsed { get; set; }
        public DateTime? LastSuccess { get; set; }
        public int FailureCount { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public string GetConnectionString()
        {
            if (!string.IsNullOrEmpty(Username) && !string.IsNullOrEmpty(Password))
            {
                return $"{Protocol}://{Username}:{Password}@{Host}:{Port}";
            }
            return $"{Protocol}://{Host}:{Port}";
        }
    }
}