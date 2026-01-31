namespace SteamCatalogFetcher.Models
{
    public class SteamAppGenre
    {
        public long Id { get; set; }
        public long AppId { get; set; }
        public string LanguageCode { get; set; } = string.Empty;
        public int GenreId { get; set; }
        public string GenreName { get; set; } = string.Empty;
    }
}