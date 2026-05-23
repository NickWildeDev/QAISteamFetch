using System.Text.Json.Serialization;

namespace SteamCatalogFetcher.Models
{
    public class SteamApp
    {
        public long Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public bool IsFree { get; set; }
        public string? HeaderImage { get; set; }
        public string? CapsuleImage { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string[] Developers { get; set; } = Array.Empty<string>();
        public string[] Publishers { get; set; } = Array.Empty<string>();
        public PriceOverview? PriceOverview { get; set; }
        public Platforms? Platforms { get; set; }
        public short? MetacriticScore { get; set; }
        public int? RecommendationsTotal { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class PriceOverview
    {
        public decimal Final { get; set; }
        public decimal Initial { get; set; }
        public int DiscountPercent { get; set; }
        public string Currency { get; set; } = string.Empty;
    }

    public class Platforms
    {
        public PlatformDetails Windows { get; set; } = new();
        public PlatformDetails Mac { get; set; } = new();
        public PlatformDetails Linux { get; set; } = new();
    }

    public class PlatformDetails
    {
        public bool Supported { get; set; }
    }

    public class SteamAppResponse
    {
        [JsonPropertyName("applist")]
        public AppListData? AppList { get; set; }
    }

    public class AppListData
    {
        [JsonPropertyName("apps")]
        public List<AppInfo>? Apps { get; set; }
    }

    public class AppInfo
    {
        [JsonPropertyName("appid")]
        public long AppId { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class SteamAppDetailsResponse
    {
        [JsonPropertyName("data")]
        public SteamAppDetail? Data { get; set; }
    }

    public class SteamAppDetail
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("is_free")]
        public bool IsFree { get; set; }
        
        [JsonPropertyName("header_image")]
        public string? HeaderImage { get; set; }
        
        [JsonPropertyName("capsule_image")]
        public string? CapsuleImage { get; set; }
        
        [JsonPropertyName("release_date")]
        public ReleaseDateInfo? ReleaseDate { get; set; }
        
        [JsonPropertyName("developers")]
        public string[]? Developers { get; set; }
        
        [JsonPropertyName("publishers")]
        public string[]? Publishers { get; set; }
        
        [JsonPropertyName("price_overview")]
        public PriceOverview? PriceOverview { get; set; }
        
        [JsonPropertyName("platforms")]
        public Platforms? Platforms { get; set; }
        
        [JsonPropertyName("metacritic")]
        public MetacriticInfo? Metacritic { get; set; }
        
        [JsonPropertyName("recommendations")]
        public RecommendationInfo? Recommendations { get; set; }
        
        [JsonPropertyName("short_description")]
        public string? ShortDescription { get; set; }
        
        [JsonPropertyName("about_the_game")]
        public string? AboutTheGame { get; set; }
        
        [JsonPropertyName("supported_languages")]
        public string? SupportedLanguages { get; set; }
        
        [JsonPropertyName("website")]
        public string? Website { get; set; }
        
        [JsonPropertyName("pc_requirements")]
        public SystemRequirements? PcRequirements { get; set; }
        
        [JsonPropertyName("mac_requirements")]
        public SystemRequirements? MacRequirements { get; set; }
        
        [JsonPropertyName("linux_requirements")]
        public SystemRequirements? LinuxRequirements { get; set; }
        
        [JsonPropertyName("legal_notice")]
        public string? LegalNotice { get; set; }
        
        [JsonPropertyName("genres")]
        public List<Genre>? Genres { get; set; }
        
        [JsonPropertyName("categories")]
        public List<Category>? Categories { get; set; }
        
        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }
    }

    public class ReleaseDateInfo
    {
        [JsonPropertyName("date")]
        public string DateString { get; set; } = string.Empty;
        
        [JsonPropertyName("coming_soon")]
        public bool ComingSoon { get; set; }
    }

    public class MetacriticInfo
    {
        [JsonPropertyName("score")]
        public short Score { get; set; }
    }

    public class RecommendationInfo
    {
        [JsonPropertyName("total")]
        public int Total { get; set; }
    }

    public class SystemRequirements
    {
        [JsonPropertyName("minimum")]
        public string? Minimum { get; set; }
        
        [JsonPropertyName("recommended")]
        public string? Recommended { get; set; }
    }

    public class Genre
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
        
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
    }

    public class Category
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
        
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
    }
}