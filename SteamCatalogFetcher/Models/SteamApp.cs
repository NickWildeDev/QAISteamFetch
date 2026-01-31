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
        public DateOnly? ReleaseDate { get; set; }
        public List<string>? Developers { get; set; }
        public List<string>? Publishers { get; set; }
        public PriceOverview? PriceOverview { get; set; }
        public Platforms? Platforms { get; set; }
        public short? MetacriticScore { get; set; }
        public int? RecommendationsTotal { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class PriceOverview
    {
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = string.Empty;

        [JsonPropertyName("initial")]
        public int Initial { get; set; }

        [JsonPropertyName("final")]
        public int Final { get; set; }

        [JsonPropertyName("discount_percent")]
        public int DiscountPercent { get; set; }

        [JsonPropertyName("initial_formatted")]
        public string InitialFormatted { get; set; } = string.Empty;

        [JsonPropertyName("final_formatted")]
        public string FinalFormatted { get; set; } = string.Empty;
    }

    public class Platforms
    {
        [JsonPropertyName("windows")]
        public bool Windows { get; set; }

        [JsonPropertyName("mac")]
        public bool Mac { get; set; }

        [JsonPropertyName("linux")]
        public bool Linux { get; set; }
    }
}