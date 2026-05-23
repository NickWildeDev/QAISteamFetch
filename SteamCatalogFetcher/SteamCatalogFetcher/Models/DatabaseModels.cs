using System;
using NpgsqlTypes;

namespace SteamCatalogFetcher.Models
{
    public class SteamApp
    {
        public long Id { get; set; }
        public string? Type { get; set; }
        public bool IsFree { get; set; }
        public string? HeaderImage { get; set; }
        public string? CapsuleImage { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string[]? Developers { get; set; }
        public string[]? Publishers { get; set; }
        public NpgsqlJsonb? PriceOverview { get; set; }
        public NpgsqlJsonb? Platforms { get; set; }
        public short? MetacriticScore { get; set; }
        public int? RecommendationsTotal { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SteamAppLocalization
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string? LanguageCode { get; set; }
        public string? Name { get; set; }
        public string? ShortDescription { get; set; }
        public string? AboutTheGame { get; set; }
        public string? SupportedLanguages { get; set; }
        public string? Website { get; set; }
        public NpgsqlJsonb? PcRequirements { get; set; }
        public NpgsqlJsonb? MacRequirements { get; set; }
        public NpgsqlJsonb? LinuxRequirements { get; set; }
        public string? LegalNotice { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SteamAppGenre
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string? LanguageCode { get; set; }
        public int GenreId { get; set; }
        public string? GenreName { get; set; }
    }

    public class SteamAppCategory
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string? LanguageCode { get; set; }
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
    }

    public class SteamAppTag
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string? LanguageCode { get; set; }
        public string? TagName { get; set; }
        public int? TagCount { get; set; }
    }

    public class Proxy
    {
        public long Id { get; set; }
        public string? Host { get; set; }
        public int Port { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? Protocol { get; set; } // http, https, socks4, socks5
        public bool IsActive { get; set; } = true;
        public DateTime? LastUsed { get; set; }
        public DateTime? LastSuccess { get; set; }
        public int FailureCount { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}