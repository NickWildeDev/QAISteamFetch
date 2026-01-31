using Dapper;
using Npgsql;
using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services
{
    public class DatabaseRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<DatabaseRepository> _logger;

        public DatabaseRepository(IConfiguration configuration, ILogger<DatabaseRepository> logger)
        {
            _connectionString = configuration.GetConnectionString("Postgres") 
                ?? throw new ArgumentException("Postgres connection string not found");
            _logger = logger;
        }

        public async Task InitializeDatabaseAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            
            // Create tables if they don't exist
            var createTablesSql = @"
                CREATE TABLE IF NOT EXISTS steam_apps (
                    id BIGINT PRIMARY KEY,
                    type VARCHAR(50),
                    is_free BOOLEAN,
                    header_image TEXT,
                    capsule_image TEXT,
                    release_date DATE,
                    developers TEXT[],
                    publishers TEXT[],
                    price_overview JSONB,
                    platforms JSONB,
                    metacritic_score SMALLINT,
                    recommendations_total INTEGER,
                    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
                    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS steam_app_localizations (
                    id BIGSERIAL PRIMARY KEY,
                    app_id BIGINT REFERENCES steam_apps(id),
                    language_code VARCHAR(10),
                    name TEXT,
                    short_description TEXT,
                    about_the_game TEXT,
                    supported_languages TEXT,
                    website TEXT,
                    pc_requirements JSONB,
                    mac_requirements JSONB,
                    linux_requirements JSONB,
                    legal_notice TEXT,
                    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
                    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
                    UNIQUE(app_id, language_code)
                );

                CREATE TABLE IF NOT EXISTS steam_app_genres (
                    id BIGSERIAL PRIMARY KEY,
                    app_id BIGINT REFERENCES steam_apps(id),
                    language_code VARCHAR(10),
                    genre_id INTEGER,
                    genre_name TEXT,
                    UNIQUE(app_id, language_code, genre_id)
                );

                CREATE TABLE IF NOT EXISTS steam_app_categories (
                    id BIGSERIAL PRIMARY KEY,
                    app_id BIGINT REFERENCES steam_apps(id),
                    language_code VARCHAR(10),
                    category_id INTEGER,
                    category_name TEXT,
                    UNIQUE(app_id, language_code, category_id)
                );

                CREATE TABLE IF NOT EXISTS steam_app_tags (
                    id BIGSERIAL PRIMARY KEY,
                    app_id BIGINT REFERENCES steam_apps(id),
                    language_code VARCHAR(10),
                    tag_name TEXT,
                    tag_count INTEGER,
                    UNIQUE(app_id, language_code, tag_name)
                );

                CREATE TABLE IF NOT EXISTS proxies (
                    id BIGSERIAL PRIMARY KEY,
                    host VARCHAR(50),
                    port INTEGER,
                    username VARCHAR(100),
                    password VARCHAR(100),
                    protocol VARCHAR(10) DEFAULT 'http',
                    is_active BOOLEAN DEFAULT TRUE,
                    last_used TIMESTAMP WITH TIME ZONE,
                    last_success TIMESTAMP WITH TIME ZONE,
                    failure_count INTEGER DEFAULT 0,
                    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
                );

                -- Create indexes
                CREATE INDEX IF NOT EXISTS idx_steam_apps_type ON steam_apps(type);
                CREATE INDEX IF NOT EXISTS idx_steam_apps_release_date ON steam_apps(release_date);
                CREATE INDEX IF NOT EXISTS idx_steam_apps_metacritic ON steam_apps(metacritic_score);
                CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_app_lang ON steam_app_localizations(app_id, language_code);
                CREATE INDEX IF NOT EXISTS idx_steam_app_genres_app_lang ON steam_app_genres(app_id, language_code);
                CREATE INDEX IF NOT EXISTS idx_steam_app_categories_app_lang ON steam_app_categories(app_id, language_code);
                CREATE INDEX IF NOT EXISTS idx_steam_app_tags_app_lang_tag ON steam_app_tags(app_id, language_code, tag_name);
            ";

            await connection.ExecuteAsync(createTablesSql);
            _logger.LogInformation("Database tables created or verified");
        }

        public async Task<IEnumerable<long>> GetProcessedAppIdsAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = "SELECT DISTINCT id FROM steam_apps";
            return await connection.QueryAsync<long>(sql);
        }

        public async Task<IEnumerable<string>> GetProcessedLanguagesForAppAsync(long appId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = "SELECT language_code FROM steam_app_localizations WHERE app_id = @AppId";
            return await connection.QueryAsync<string>(sql, new { AppId = appId });
        }

        public async Task UpsertSteamAppAsync(SteamApp app)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            
            const string sql = @"
                INSERT INTO steam_apps (
                    id, type, is_free, header_image, capsule_image, release_date, 
                    developers, publishers, price_overview, platforms, metacritic_score, 
                    recommendations_total, created_at, updated_at
                ) VALUES (
                    @Id, @Type, @IsFree, @HeaderImage, @CapsuleImage, @ReleaseDate,
                    @Developers, @Publishers, @PriceOverview, @Platforms, @MetacriticScore,
                    @RecommendationsTotal, @CreatedAt, @UpdatedAt
                )
                ON CONFLICT (id) 
                DO UPDATE SET
                    type = EXCLUDED.type,
                    is_free = EXCLUDED.is_free,
                    header_image = EXCLUDED.header_image,
                    capsule_image = EXCLUDED.capsule_image,
                    release_date = EXCLUDED.release_date,
                    developers = EXCLUDED.developers,
                    publishers = EXCLUDED.publishers,
                    price_overview = EXCLUDED.price_overview,
                    platforms = EXCLUDED.platforms,
                    metacritic_score = EXCLUDED.metacritic_score,
                    recommendations_total = EXCLUDED.recommendations_total,
                    updated_at = EXCLUDED.updated_at;";
            
            await connection.ExecuteAsync(sql, app);
        }

        public async Task UpsertSteamAppLocalizationAsync(SteamAppLocalization localization)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            
            const string sql = @"
                INSERT INTO steam_app_localizations (
                    app_id, language_code, name, short_description, about_the_game,
                    supported_languages, website, pc_requirements, mac_requirements,
                    linux_requirements, legal_notice, created_at, updated_at
                ) VALUES (
                    @AppId, @LanguageCode, @Name, @ShortDescription, @AboutTheGame,
                    @SupportedLanguages, @Website, @PcRequirements, @MacRequirements,
                    @LinuxRequirements, @LegalNotice, @CreatedAt, @UpdatedAt
                )
                ON CONFLICT (app_id, language_code)
                DO UPDATE SET
                    name = EXCLUDED.name,
                    short_description = EXCLUDED.short_description,
                    about_the_game = EXCLUDED.about_the_game,
                    supported_languages = EXCLUDED.supported_languages,
                    website = EXCLUDED.website,
                    pc_requirements = EXCLUDED.pc_requirements,
                    mac_requirements = EXCLUDED.mac_requirements,
                    linux_requirements = EXCLUDED.linux_requirements,
                    legal_notice = EXCLUDED.legal_notice,
                    updated_at = EXCLUDED.updated_at;";
            
            await connection.ExecuteAsync(sql, localization);
        }

        public async Task InsertSteamAppGenresAsync(IEnumerable<SteamAppGenre> genres)
        {
            if (!genres.Any()) return;
            
            await using var connection = new NpgsqlConnection(_connectionString);
            
            const string sql = @"
                INSERT INTO steam_app_genres (app_id, language_code, genre_id, genre_name)
                VALUES (@AppId, @LanguageCode, @GenreId, @GenreName)
                ON CONFLICT (app_id, language_code, genre_id) DO NOTHING;";
            
            await connection.ExecuteAsync(sql, genres);
        }

        public async Task InsertSteamAppCategoriesAsync(IEnumerable<SteamAppCategory> categories)
        {
            if (!categories.Any()) return;
            
            await using var connection = new NpgsqlConnection(_connectionString);
            
            const string sql = @"
                INSERT INTO steam_app_categories (app_id, language_code, category_id, category_name)
                VALUES (@AppId, @LanguageCode, @CategoryId, @CategoryName)
                ON CONFLICT (app_id, language_code, category_id) DO NOTHING;";
            
            await connection.ExecuteAsync(sql, categories);
        }

        public async Task InsertSteamAppTagsAsync(IEnumerable<SteamAppTag> tags)
        {
            if (!tags.Any()) return;
            
            await using var connection = new NpgsqlConnection(_connectionString);
            
            const string sql = @"
                INSERT INTO steam_app_tags (app_id, language_code, tag_name, tag_count)
                VALUES (@AppId, @LanguageCode, @TagName, @TagCount)
                ON CONFLICT (app_id, language_code, tag_name) DO NOTHING;";
            
            await connection.ExecuteAsync(sql, tags);
        }

        public async Task<IEnumerable<Proxy>> GetAllProxiesAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = "SELECT * FROM proxies ORDER BY id";
            return await connection.QueryAsync<Proxy>(sql);
        }

        public async Task AddProxyAsync(Proxy proxy)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            
            const string sql = @"
                INSERT INTO proxies (host, port, username, password, protocol, is_active)
                VALUES (@Host, @Port, @Username, @Password, @Protocol, @IsActive)";
            
            await connection.ExecuteAsync(sql, proxy);
        }
    }
}