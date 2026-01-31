namespace SteamCatalogFetcher.Models
{
    public class SteamAppCategory
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string LanguageCode { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }
}