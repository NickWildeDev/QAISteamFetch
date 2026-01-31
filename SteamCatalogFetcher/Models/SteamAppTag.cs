namespace SteamCatalogFetcher.Models
{
    public class SteamAppTag
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string LanguageCode { get; set; } = string.Empty;
        public string TagName { get; set; } = string.Empty;
        public int? TagCount { get; set; }
    }
}