using Dapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Npgsql;
using SteamCatalogFetcher.Models;
using System.Text.Json;

namespace SteamCatalogFetcher.Services.Database
{
    public class DatabaseRepository : IDatabaseRepository
    {
        private readonly ILogger<DatabaseRepository> _logger;
        private readonly string _connectionString;

        public DatabaseRepository(ILogger<DatabaseRepository> logger, IConfiguration configuration)
        {
            _logger = logger;
            _connectionString = configuration.GetConnectionString("Postgres") 
                ?? throw new ArgumentException("Postgres connection string not found");
        }

        public async Task InitializeDatabaseAsync()
        {
            _logger.LogInformation("Initializing database schema...");

            using var connection = new NpgsqlConnection(_connectionString);
            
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

                CREATE INDEX IF NOT EXISTS idx_steam_apps_type ON steam_apps(type);
                CREATE INDEX IF NOT EXISTS idx_steam_apps_release_date ON steam_apps(release_date);
                CREATE INDEX IF NOT EXISTS idx_steam_apps_metacritic ON steam_apps(metacritic_score);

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

                CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_app_lang ON steam_app_localizations(app_id, language_code);
                CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_name_gin ON steam_app_localizations USING gin(to_tsvector('english', name));

                CREATE TABLE IF NOT EXISTS steam_app_genres (
                    id BIGSERIAL PRIMARY KEY,
                    app_id BIGINT REFERENCES steam_apps(id),
                    language_code VARCHAR(10),
                    genre_id INTEGER,
                    genre_name TEXT,
                    UNIQUE(app_id, language_code, genre_id)
                );

                CREATE INDEX IF NOT EXISTS idx_steam_app_genres_app ON steam_app_genres(app_id);
                CREATE INDEX IF NOT EXISTS idx_steam_app_genres_lang ON steam_app_genres(language_code);

                CREATE TABLE IF NOT EXISTS steam_app_categories (
                    id BIGSERIAL PRIMARY KEY,
                    app_id BIGINT REFERENCES steam_apps(id),
                    language_code VARCHAR(10),
                    category_id INTEGER,
                    category_name TEXT,
                    UNIQUE(app_id, language_code, category_id)
                );

                CREATE INDEX IF NOT EXISTS idx_steam_app_categories_app ON steam_app_categories(app_id);
                CREATE INDEX IF NOT EXISTS idx_steam_app_categories_lang ON steam_app_categories(language_code);

                CREATE TABLE IF NOT EXISTS steam_app_tags (
                    id BIGSERIAL PRIMARY KEY,
                    app_id BIGINT REFERENCES steam_apps(id),
                    language_code VARCHAR(10),
                    tag_name TEXT,
                    tag_count INTEGER,
                    UNIQUE(app_id, language_code, tag_name)
                );

                CREATE INDEX IF NOT EXISTS idx_steam_app_tags_app ON steam_app_tags(app_id);
                CREATE INDEX IF NOT EXISTS idx_steam_app_tags_lang ON steam_app_tags(language_code);
                CREATE INDEX IF NOT EXISTS idx_steam_app_tags_name ON steam_app_tags(tag_name);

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
            ";

            await connection.ExecuteAsync(createTablesSql);
            _logger.LogInformation("Database schema initialized successfully");
        }

        public async Task<bool> SaveSteamAppAsync(SteamApp app)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_apps (id, type, is_free, header_image, capsule_image, release_date, 
                                          developers, publishers, price_overview, platforms, metacritic_score, 
                                          recommendations_total, created_at, updated_at)
                    VALUES (@Id, @Type, @IsFree, @HeaderImage, @CapsuleImage, @ReleaseDate,
                           @Developers, @Publishers, @PriceOverview, @Platforms, @MetacriticScore,
                           @RecommendationsTotal, @CreatedAt, @UpdatedAt)
                    ON CONFLICT (id) DO UPDATE SET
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
                        updated_at = EXCLUDED.updated_at
                ";

                var rowsAffected = await connection.ExecuteAsync(sql, app);
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Steam app {appId}", app.Id);
                return false;
            }
        }

        public async Task<bool> SaveSteamAppLocalizationAsync(SteamAppLocalization localization)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_localizations (app_id, language_code, name, short_description, 
                                                        about_the_game, supported_languages, website, 
                                                        pc_requirements, mac_requirements, linux_requirements, legal_notice,
                                                        created_at, updated_at)
                    VALUES (@AppId, @LanguageCode, @Name, @ShortDescription, @AboutTheGame, 
                           @SupportedLanguages, @Website, @PcRequirements, @MacRequirements, 
                           @LinuxRequirements, @LegalNotice, @CreatedAt, @UpdatedAt)
                    ON CONFLICT (app_id, language_code) DO UPDATE SET
                        name = EXCLUDED.name,
                        short_description = EXCLUDED.short_description,
                        about_the_game = EXCLUDED.about_the_game,
                        supported_languages = EXCLUDED.supported_languages,
                        website = EXCLUDED.website,
                        pc_requirements = EXCLUDED.pc_requirements,
                        mac_requirements = EXCLUDED.mac_requirements,
                        linux_requirements = EXCLUDED.linux_requirements,
                        legal_notice = EXCLUDED.legal_notice,
                        updated_at = EXCLUDED.updated_at
                ";

                var rowsAffected = await connection.ExecuteAsync(sql, localization);
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Steam app localization for app {appId}, language {language}", 
                    localization.AppId, localization.LanguageCode);
                return false;
            }
        }

        public async Task<bool> SaveSteamAppGenresAsync(IEnumerable<SteamAppGenre> genres)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_genres (app_id, language_code, genre_id, genre_name)
                    VALUES (@AppId, @LanguageCode, @GenreId, @GenreName)
                    ON CONFLICT (app_id, language_code, genre_id) DO UPDATE SET
                        genre_name = EXCLUDED.genre_name
                ";

                var rowsAffected = await connection.ExecuteAsync(sql, genres);
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Steam app genres");
                return false;
            }
        }

        public async Task<bool> SaveSteamAppCategoriesAsync(IEnumerable<SteamAppCategory> categories)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_categories (app_id, language_code, category_id, category_name)
                    VALUES (@AppId, @LanguageCode, @CategoryId, @CategoryName)
                    ON CONFLICT (app_id, language_code, category_id) DO UPDATE SET
                        category_name = EXCLUDED.category_name
                ";

                var rowsAffected = await connection.ExecuteAsync(sql, categories);
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Steam app categories");
                return false;
            }
        }

        public async Task<bool> SaveSteamAppTagsAsync(IEnumerable<SteamAppTag> tags)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_tags (app_id, language_code, tag_name, tag_count)
                    VALUES (@AppId, @LanguageCode, @TagName, @TagCount)
                    ON CONFLICT (app_id, language_code, tag_name) DO UPDATE SET
                        tag_count = EXCLUDED.tag_count
                ";

                var rowsAffected = await connection.ExecuteAsync(sql, tags);
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Steam app tags");
                return false;
            }
        }

        public async Task<bool> AppExistsAsync(long appId)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            
            var sql = "SELECT COUNT(1) FROM steam_apps WHERE id = @AppId";
            var count = await connection.QuerySingleAsync<long>(sql, new { AppId = appId });
            return count > 0;
        }

        public async Task<bool> LocalizationExistsAsync(long appId, string languageCode)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            
            var sql = "SELECT COUNT(1) FROM steam_app_localizations WHERE app_id = @AppId AND language_code = @LanguageCode";
            var count = await connection.QuerySingleAsync<long>(sql, new { AppId = appId, LanguageCode = languageCode });
            return count > 0;
        }

        public async Task<int> GetProcessedAppsCountAsync()
        {
            using var connection = new NpgsqlConnection(_connectionString);
            
            var sql = "SELECT COUNT(*) FROM steam_apps";
            return await connection.QuerySingleAsync<int>(sql);
        }

        public async Task<int> GetProcessedLocalizationsCountAsync()
        {
            using var connection = new NpgsqlConnection(_connectionString);
            
            var sql = "SELECT COUNT(*) FROM steam_app_localizations";
            return await connection.QuerySingleAsync<int>(sql);
        }
    }
}