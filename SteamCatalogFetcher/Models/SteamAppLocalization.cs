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
}