namespace SteamCatalogFetcher.Models
{
    public class SteamAppLocalization
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string LanguageCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public string? AboutTheGame { get; set; }
        public string? SupportedLanguages { get; set; }
        public string? Website { get; set; }
        public object? PcRequirements { get; set; }
        public object? MacRequirements { get; set; }
        public object? LinuxRequirements { get; set; }
        public string? LegalNotice { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SteamAppGenre
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string LanguageCode { get; set; } = string.Empty;
        public int GenreId { get; set; }
        public string GenreName { get; set; } = string.Empty;
    }

    public class SteamAppCategory
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string LanguageCode { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }

    public class SteamAppTag
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string LanguageCode { get; set; } = string.Empty;
        public string TagName { get; set; } = string.Empty;
        public int? TagCount { get; set; }
    }

    public class Proxy
    {
        public long Id { get; set; }
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string Protocol { get; set; } = "http";
        public bool IsActive { get; set; } = true;
        public DateTime? LastUsed { get; set; }
        public DateTime? LastSuccess { get; set; }
        public int FailureCount { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}