using Dapper;
using Npgsql;
using SteamCatalogFetcher.Models;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public interface IDatabaseRepository
    {
        Task<bool> InitializeDatabaseAsync();
        Task<int> UpsertAppAsync(SteamApp app);
        Task<int> UpsertLocalizationAsync(SteamAppLocalization localization);
        Task<int> InsertGenreAsync(SteamAppGenre genre);
        Task<int> InsertCategoryAsync(SteamAppCategory category);
        Task<int> InsertTagAsync(SteamAppTag tag);
        Task<bool> AppExistsAsync(long appId);
        Task<bool> LocalizationExistsAsync(long appId, string languageCode);
        Task<List<long>> GetProcessedAppsAsync();
        Task<List<string>> GetProcessedLanguagesForAppAsync(long appId);
    }

    public class DatabaseRepository : IDatabaseRepository
    {
        private readonly string _connectionString;
        private readonly ILogger _logger;

        public DatabaseRepository(string connectionString, ILogger logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        public async Task<bool> InitializeDatabaseAsync()
        {
            try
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
                        UNIQUE (app_id, language_code)
                    );

                    CREATE TABLE IF NOT EXISTS steam_app_genres (
                        id BIGSERIAL PRIMARY KEY,
                        app_id BIGINT REFERENCES steam_apps(id),
                        language_code VARCHAR(10),
                        genre_id INTEGER,
                        genre_name TEXT,
                        UNIQUE (app_id, language_code, genre_id)
                    );

                    CREATE TABLE IF NOT EXISTS steam_app_categories (
                        id BIGSERIAL PRIMARY KEY,
                        app_id BIGINT REFERENCES steam_apps(id),
                        language_code VARCHAR(10),
                        category_id INTEGER,
                        category_name TEXT,
                        UNIQUE (app_id, language_code, category_id)
                    );

                    CREATE TABLE IF NOT EXISTS steam_app_tags (
                        id BIGSERIAL PRIMARY KEY,
                        app_id BIGINT REFERENCES steam_apps(id),
                        language_code VARCHAR(10),
                        tag_name TEXT,
                        tag_count INTEGER,
                        UNIQUE (app_id, language_code, tag_name)
                    );

                    CREATE TABLE IF NOT EXISTS proxies (
                        id BIGSERIAL PRIMARY KEY,
                        host VARCHAR(50),
                        port INTEGER,
                        username VARCHAR(100),
                        password VARCHAR(100),
                        protocol VARCHAR(10),
                        is_active BOOLEAN DEFAULT TRUE,
                        last_used TIMESTAMP WITH TIME ZONE,
                        last_success TIMESTAMP WITH TIME ZONE,
                        failure_count INTEGER DEFAULT 0,
                        created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
                    );

                    -- Create indexes
                    CREATE INDEX IF NOT EXISTS idx_steam_apps_type ON steam_apps(type);
                    CREATE INDEX IF NOT EXISTS idx_steam_apps_release_date ON steam_apps(release_date);
                    CREATE INDEX IF NOT EXISTS idx_steam_apps_metacritic_score ON steam_apps(metacritic_score);
                    CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_app_lang ON steam_app_localizations(app_id, language_code);
                    CREATE INDEX IF NOT EXISTS idx_steam_app_genres_app_lang ON steam_app_genres(app_id, language_code);
                    CREATE INDEX IF NOT EXISTS idx_steam_app_categories_app_lang ON steam_app_categories(app_id, language_code);
                    CREATE INDEX IF NOT EXISTS idx_steam_app_tags_app_lang_tag ON steam_app_tags(app_id, language_code, tag_name);
                ";

                await connection.ExecuteAsync(createTablesSql);
                _logger.Information("Database initialized successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error initializing database");
                return false;
            }
        }

        public async Task<int> UpsertAppAsync(SteamApp app)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_apps (
                        id, type, is_free, header_image, capsule_image, release_date, 
                        developers, publishers, price_overview, platforms, metacritic_score, 
                        recommendations_total, updated_at
                    ) VALUES (
                        @Id, @Type, @IsFree, @HeaderImage, @CapsuleImage, @ReleaseDate,
                        @Developers, @Publishers, @PriceOverview, @Platforms, @MetacriticScore,
                        @RecommendationsTotal, @UpdatedAt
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
                        updated_at = EXCLUDED.updated_at
                ";

                var parameters = new
                {
                    app.Id,
                    app.Type,
                    app.IsFree,
                    app.HeaderImage,
                    app.CapsuleImage,
                    app.ReleaseDate,
                    app.Developers,
                    app.Publishers,
                    PriceOverview = app.PriceOverview != null ? 
                        System.Text.Json.JsonSerializer.Serialize(app.PriceOverview) : null as object,
                    Platforms = app.Platforms != null ? 
                        System.Text.Json.JsonSerializer.Serialize(app.Platforms) : null as object,
                    app.MetacriticScore,
                    app.RecommendationsTotal,
                    app.UpdatedAt
                };

                return await connection.ExecuteAsync(sql, parameters);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error upserting app {AppId}", app.Id);
                throw;
            }
        }

        public async Task<int> UpsertLocalizationAsync(SteamAppLocalization localization)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_localizations (
                        app_id, language_code, name, short_description, about_the_game,
                        supported_languages, website, pc_requirements, mac_requirements,
                        linux_requirements, legal_notice, updated_at
                    ) VALUES (
                        @AppId, @LanguageCode, @Name, @ShortDescription, @AboutTheGame,
                        @SupportedLanguages, @Website, @PcRequirements, @MacRequirements,
                        @LinuxRequirements, @LegalNotice, @UpdatedAt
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
                        updated_at = EXCLUDED.updated_at
                ";

                var parameters = new
                {
                    localization.AppId,
                    localization.LanguageCode,
                    localization.Name,
                    localization.ShortDescription,
                    localization.AboutTheGame,
                    localization.SupportedLanguages,
                    localization.Website,
                    PcRequirements = localization.PcRequirements != null ? 
                        System.Text.Json.JsonSerializer.Serialize(localization.PcRequirements) : null as object,
                    MacRequirements = localization.MacRequirements != null ? 
                        System.Text.Json.JsonSerializer.Serialize(localization.MacRequirements) : null as object,
                    LinuxRequirements = localization.LinuxRequirements != null ? 
                        System.Text.Json.JsonSerializer.Serialize(localization.LinuxRequirements) : null as object,
                    localization.LegalNotice,
                    localization.UpdatedAt
                };

                return await connection.ExecuteAsync(sql, parameters);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error upserting localization for app {AppId} in language {LanguageCode}", 
                    localization.AppId, localization.LanguageCode);
                throw;
            }
        }

        public async Task<int> InsertGenreAsync(SteamAppGenre genre)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_genres (app_id, language_code, genre_id, genre_name)
                    VALUES (@AppId, @LanguageCode, @GenreId, @GenreName)
                    ON CONFLICT (app_id, language_code, genre_id) 
                    DO NOTHING
                ";

                return await connection.ExecuteAsync(sql, genre);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error inserting genre for app {AppId} in language {LanguageCode}", 
                    genre.AppId, genre.LanguageCode);
                throw;
            }
        }

        public async Task<int> InsertCategoryAsync(SteamAppCategory category)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_categories (app_id, language_code, category_id, category_name)
                    VALUES (@AppId, @LanguageCode, @CategoryId, @CategoryName)
                    ON CONFLICT (app_id, language_code, category_id) 
                    DO NOTHING
                ";

                return await connection.ExecuteAsync(sql, category);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error inserting category for app {AppId} in language {LanguageCode}", 
                    category.AppId, category.LanguageCode);
                throw;
            }
        }

        public async Task<int> InsertTagAsync(SteamAppTag tag)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = @"
                    INSERT INTO steam_app_tags (app_id, language_code, tag_name, tag_count)
                    VALUES (@AppId, @LanguageCode, @TagName, @TagCount)
                    ON CONFLICT (app_id, language_code, tag_name) 
                    DO NOTHING
                ";

                return await connection.ExecuteAsync(sql, tag);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error inserting tag for app {AppId} in language {LanguageCode}", 
                    tag.AppId, tag.LanguageCode);
                throw;
            }
        }

        public async Task<bool> AppExistsAsync(long appId)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = "SELECT COUNT(*) FROM steam_apps WHERE id = @AppId";
                var count = await connection.QuerySingleAsync<int>(sql, new { AppId = appId });
                
                return count > 0;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error checking if app exists: {AppId}", appId);
                return false;
            }
        }

        public async Task<bool> LocalizationExistsAsync(long appId, string languageCode)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = "SELECT COUNT(*) FROM steam_app_localizations WHERE app_id = @AppId AND language_code = @LanguageCode";
                var count = await connection.QuerySingleAsync<int>(sql, new { AppId = appId, LanguageCode = languageCode });
                
                return count > 0;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error checking if localization exists for app {AppId} in language {LanguageCode}", appId, languageCode);
                return false;
            }
        }

        public async Task<List<long>> GetProcessedAppsAsync()
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = "SELECT DISTINCT id FROM steam_apps ORDER BY id";
                return (await connection.QueryAsync<long>(sql)).AsList();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error getting processed apps");
                return new List<long>();
            }
        }

        public async Task<List<string>> GetProcessedLanguagesForAppAsync(long appId)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                
                var sql = "SELECT DISTINCT language_code FROM steam_app_localizations WHERE app_id = @AppId";
                return (await connection.QueryAsync<string>(sql, new { AppId = appId })).AsList();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error getting processed languages for app {AppId}", appId);
                return new List<string>();
            }
        }
    }
}