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
        public List<SteamAppBasic>? Apps { get; set; }
    }

    public class SteamAppBasic
    {
        [JsonPropertyName("appid")]
        public int AppId { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    public class SteamAppDetailsResponse
    {
        [JsonPropertyName("data")]
        public SteamAppDetail? Data { get; set; }

        [JsonPropertyName("success")]
        public bool Success { get; set; }
    }

    public class SteamAppDetail
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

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
        public PlatformsInfo? Platforms { get; set; }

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
        public PcRequirements? PcRequirements { get; set; }

        [JsonPropertyName("mac_requirements")]
        public MacRequirements? MacRequirements { get; set; }

        [JsonPropertyName("linux_requirements")]
        public LinuxRequirements? LinuxRequirements { get; set; }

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
        [JsonPropertyName("coming_soon")]
        public bool ComingSoon { get; set; }

        [JsonPropertyName("date")]
        public string? DateString { get; set; }
    }

    public class PriceOverview
    {
        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        [JsonPropertyName("initial")]
        public int Initial { get; set; }

        [JsonPropertyName("final")]
        public int Final { get; set; }

        [JsonPropertyName("discount_percent")]
        public int DiscountPercent { get; set; }

        [JsonPropertyName("initial_formatted")]
        public string? InitialFormatted { get; set; }

        [JsonPropertyName("final_formatted")]
        public string? FinalFormatted { get; set; }
    }

    public class PlatformsInfo
    {
        [JsonPropertyName("windows")]
        public bool Windows { get; set; }

        [JsonPropertyName("mac")]
        public bool Mac { get; set; }

        [JsonPropertyName("linux")]
        public bool Linux { get; set; }
    }

    public class MetacriticInfo
    {
        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }

    public class RecommendationsInfo
    {
        [JsonPropertyName("total")]
        public int Total { get; set; }
    }

    public class PcRequirements
    {
        [JsonPropertyName("minimum")]
        public string? Minimum { get; set; }

        [JsonPropertyName("recommended")]
        public string? Recommended { get; set; }
    }

    public class MacRequirements
    {
        [JsonPropertyName("minimum")]
        public string? Minimum { get; set; }

        [JsonPropertyName("recommended")]
        public string? Recommended { get; set; }
    }

    public class LinuxRequirements
    {
        [JsonPropertyName("minimum")]
        public string? Minimum { get; set; }

        [JsonPropertyName("recommended")]
        public string? Recommended { get; set; }
    }

    public class Genre
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }

    public class Category
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}