using System.Text.Json.Serialization;

namespace SteamCatalogFetcher.Models
{
    public class SteamAppListResponse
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
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Apps { get; set; }
    }

    public class AppDetailsData
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public AppData? Data { get; set; }
    }

    public class AppData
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
        public List<string>? Developers { get; set; }

        [JsonPropertyName("publishers")]
        public List<string>? Publishers { get; set; }

        [JsonPropertyName("price_overview")]
        public PriceOverview? PriceOverview { get; set; }

        [JsonPropertyName("platforms")]
        public Platforms? Platforms { get; set; }

        [JsonPropertyName("metacritic")]
        public MetacriticInfo? Metacritic { get; set; }

        [JsonPropertyName("recommendations")]
        public RecommendationsInfo? Recommendations { get; set; }

        [JsonPropertyName("short_description")]
        public string? ShortDescription { get; set; }

        [JsonPropertyName("about_the_game")]
        public string? AboutTheGame { get; set; }

        [JsonPropertyName("supported_languages")]
        public string? SupportedLanguages { get; set; }

        [JsonPropertyName("website")]
        public string? Website { get; set; }

        [JsonPropertyName("pc_requirements")]
        public PcRequirementsInfo? PcRequirements { get; set; }

        [JsonPropertyName("mac_requirements")]
        public object? MacRequirements { get; set; }

        [JsonPropertyName("linux_requirements")]
        public object? LinuxRequirements { get; set; }

        [JsonPropertyName("legal_notice")]
        public string? LegalNotice { get; set; }

        [JsonPropertyName("genres")]
        public List<GenreInfo>? Genres { get; set; }

        [JsonPropertyName("categories")]
        public List<CategoryInfo>? Categories { get; set; }

        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }
    }

    public class ReleaseDateInfo
    {
        [JsonPropertyName("coming_soon")]
        public bool ComingSoon { get; set; }

        [JsonPropertyName("date")]
        public string? Date { get; set; }
    }

    public class MetacriticInfo
    {
        [JsonPropertyName("score")]
        public int Score { get; set; }
    }

    public class RecommendationsInfo
    {
        [JsonPropertyName("total")]
        public int Total { get; set; }
    }

    public class PcRequirementsInfo
    {
        [JsonPropertyName("minimum")]
        public string? Minimum { get; set; }

        [JsonPropertyName("recommended")]
        public string? Recommended { get; set; }
    }

    public class GenreInfo
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
    }

    public class CategoryInfo
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
    }
}