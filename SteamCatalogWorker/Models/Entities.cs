namespace SteamCatalogWorker.Models;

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
    public string? PriceOverview { get; set; }
    public string? Platforms { get; set; }
    public short? MetacriticScore { get; set; }
    public int? RecommendationsTotal { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SteamAppLocalization
{
    public long Id { get; set; }
    public long AppId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string AboutTheGame { get; set; } = string.Empty;
    public string SupportedLanguages { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string? PcRequirements { get; set; }
    public string? MacRequirements { get; set; }
    public string? LinuxRequirements { get; set; }
    public string? LegalNotice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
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

public class ProxyInfo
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
    public int FailureCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SteamAppListResponse
{
    public Applist Applist { get; set; } = new();
}

public class Applist
{
    public List<App> Apps { get; set; } = new();
}

public class App
{
    public int Appid { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class SteamAppDetailsResponse
{
    public int Success { get; set; }
    public AppDetails? Data { get; set; }
}

public class AppDetails
{
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SteamAppid { get; set; }
    public List<string>? RequiredAge { get; set; }
    public bool IsFree { get; set; }
    public string? ControllerSupport { get; set; }
    public string? Dlccompatible { get; set; }
    public List<int>? Dlc { get; set; }
    public string? DetailedDescription { get; set; }
    public string? AboutTheGame { get; set; }
    public string? ShortDescription { get; set; }
    public string? Fullgame { get; set; }
    public string? SupportedLanguages { get; set; }
    public string? HeaderImage { get; set; }
    public string? CapsuleImage { get; set; }
    public string? CapsuleImagev5 { get; set; }
    public string? Website { get; set; }
    public List<Developer>? Developers { get; set; }
    public List<Publisher>? Publishers { get; set; }
    public PriceOverview? PriceOverview { get; set; }
    public Platforms? Platforms { get; set; }
    public Metacritic? Metacritic { get; set; }
    public Categories? Categories { get; set; }
    public Genres? Genres { get; set; }
    public Screenshots? Screenshots { get; set; }
    public Movies? Movies { get; set; }
    public Recommendations? Recommendations { get; set; }
    public Achievements? Achievements { get; set; }
    public ReleaseDate? ReleaseDate { get; set; }
    public SupportInfo? SupportInfo { get; set; }
    public string? Background { get; set; }
    public ContentDescriptors? ContentDescriptors { get; set; }
    public Ratings? Ratings { get; set; }
    public Notes? Notes { get; set; }
    public LegalNotice { get; set; }
    public PcRequirements? PcRequirements { get; set; }
    public MacRequirements? MacRequirements { get; set; }
    public LinuxRequirements? LinuxRequirements { get; set; }
    public Dictionary<string, string>? Tags { get; set; }
}

public class Developer
{
    public string DeveloperId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class Publisher
{
    public string PublisherId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class PriceOverview
{
    public string Currency { get; set; } = string.Empty;
    public int Initial { get; set; }
    public int Final { get; set; }
    public int DiscountPercent { get; set; }
    public string InitialFormatted { get; set; } = string.Empty;
    public string FinalFormatted { get; set; } = string.Empty;
}

public class Platforms
{
    public bool Windows { get; set; }
    public bool Mac { get; set; }
    public bool Linux { get; set; }
}

public class Metacritic
{
    public int Score { get; set; }
    public string Url { get; set; } = string.Empty;
}

public class Categories
{
    public List<CategoryItem> Items { get; set; } = new();
}

public class CategoryItem
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class Genres
{
    public List<GenreItem> Items { get; set; } = new();
}

public class GenreItem
{
    public string Id { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class Screenshots
{
    public List<ScreenshotItem> Items { get; set; } = new();
}

public class ScreenshotItem
{
    public int Id { get; set; }
    public string PathThumbnail { get; set; } = string.Empty;
    public string PathFull { get; set; } = string.Empty;
}

public class Movies
{
    public List<MovieItem> Items { get; set; } = new();
}

public class MovieItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Thumbnail { get; set; } = string.Empty;
    public Webm? Webm { get; set; }
    public Mp4? Mp4 { get; set; }
    public bool Highlight { get; set; }
}

public class Webm
{
    public string _480 { get; set; } = string.Empty;
    public string Max { get; set; } = string.Empty;
}

public class Mp4
{
    public string _480 { get; set; } = string.Empty;
    public string Max { get; set; } = string.Empty;
}

public class Recommendations
{
    public int Total { get; set; }
}

public class Achievements
{
    public int Total { get; set; }
    public List<AchievementItem> Highlighted { get; set; } = new();
}

public class AchievementItem
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}

public class ReleaseDate
{
    public bool ComingSoon { get; set; }
    public string Date { get; set; } = string.Empty;
}

public class SupportInfo
{
    public string Url { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class ContentDescriptors
{
    public List<int> Ids { get; set; } = new();
    public List<string> Notes { get; set; } = new();
}

public class Ratings
{
    public Esrb? Esrb { get; set; }
}

public class Esrb
{
    public string Rating { get; set; } = string.Empty;
    public string Descriptors { get; set; } = string.Empty;
}

public class Notes
{
    public string General { get; set; } = string.Empty;
}

public class PlatformRequirements
{
    public string Minimum { get; set; } = string.Empty;
    public string Recommended { get; set; } = string.Empty;
}

public class LegalNotice
{
    public string Notice { get; set; } = string.Empty;
}
