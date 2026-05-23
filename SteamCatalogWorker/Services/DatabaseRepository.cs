using System.Text.Json;
using Dapper;
using Npgsql;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Services;

public interface IDatabaseRepository
{
    Task InitializeSchemaAsync(CancellationToken cancellationToken);
    Task<bool> AppExistsAsync(long appId, CancellationToken cancellationToken);
    Task SaveAppAsync(SteamApp app, CancellationToken cancellationToken);
    Task SaveLocalizationAsync(SteamAppLocalization localization, CancellationToken cancellationToken);
    Task SaveGenresAsync(IEnumerable<SteamAppGenre> genres, CancellationToken cancellationToken);
    Task SaveCategoriesAsync(IEnumerable<SteamAppCategory> categories, CancellationToken cancellationToken);
    Task SaveTagsAsync(IEnumerable<SteamAppTag> tags, CancellationToken cancellationToken);
    Task<(long totalApps, long processedApps)> GetProgressAsync(CancellationToken cancellationToken);
    Task<bool> LocalizationExistsAsync(long appId, string languageCode, CancellationToken cancellationToken);
    Task MarkProcessingCompleteAsync(long appId, string languageCode, CancellationToken cancellationToken);
}

public class DatabaseRepository : IDatabaseRepository
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseRepository> _logger;

    public DatabaseRepository(string connectionString, ILogger<DatabaseRepository> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    private NpgsqlConnection CreateConnection() => new(_connectionString);

    public async Task InitializeSchemaAsync(CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string schemaSql = @"
            -- Enable required extensions
            CREATE EXTENSION IF NOT EXISTS pg_trgm;

            -- Main apps table
            CREATE TABLE IF NOT EXISTS steam_apps (
                id BIGINT PRIMARY KEY,
                type VARCHAR(50) NOT NULL,
                is_free BOOLEAN NOT NULL DEFAULT FALSE,
                header_image TEXT,
                capsule_image TEXT,
                release_date DATE,
                developers TEXT[] NOT NULL DEFAULT '{}',
                publishers TEXT[] NOT NULL DEFAULT '{}',
                price_overview JSONB,
                platforms JSONB NOT NULL DEFAULT '{}',
                metacritic_score SMALLINT,
                recommendations_total INTEGER,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            -- Localizations table
            CREATE TABLE IF NOT EXISTS steam_app_localizations (
                id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                app_id BIGINT NOT NULL REFERENCES steam_apps(id) ON DELETE CASCADE,
                language_code VARCHAR(10) NOT NULL,
                name TEXT NOT NULL,
                short_description TEXT NOT NULL,
                about_the_game TEXT NOT NULL,
                supported_languages TEXT NOT NULL,
                website TEXT,
                pc_requirements JSONB,
                mac_requirements JSONB,
                linux_requirements JSONB,
                legal_notice TEXT,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                UNIQUE (app_id, language_code)
            );

            -- Genres table
            CREATE TABLE IF NOT EXISTS steam_app_genres (
                id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                app_id BIGINT NOT NULL REFERENCES steam_apps(id) ON DELETE CASCADE,
                language_code VARCHAR(10) NOT NULL,
                genre_id INTEGER NOT NULL,
                genre_name TEXT NOT NULL,
                UNIQUE (app_id, language_code, genre_id)
            );

            -- Categories table
            CREATE TABLE IF NOT EXISTS steam_app_categories (
                id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                app_id BIGINT NOT NULL REFERENCES steam_apps(id) ON DELETE CASCADE,
                language_code VARCHAR(10) NOT NULL,
                category_id INTEGER NOT NULL,
                category_name TEXT NOT NULL,
                UNIQUE (app_id, language_code, category_id)
            );

            -- Tags table
            CREATE TABLE IF NOT EXISTS steam_app_tags (
                id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                app_id BIGINT NOT NULL REFERENCES steam_apps(id) ON DELETE CASCADE,
                language_code VARCHAR(10) NOT NULL,
                tag_name TEXT NOT NULL,
                tag_count INTEGER,
                UNIQUE (app_id, language_code, tag_name)
            );

            -- Processing progress tracking
            CREATE TABLE IF NOT EXISTS processing_progress (
                id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                app_id BIGINT NOT NULL,
                language_code VARCHAR(10) NOT NULL,
                status VARCHAR(20) NOT NULL DEFAULT 'pending',
                completed_at TIMESTAMPTZ,
                UNIQUE (app_id, language_code)
            );

            -- Proxies table
            CREATE TABLE IF NOT EXISTS proxies (
                id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                host VARCHAR(50) NOT NULL,
                port INTEGER NOT NULL,
                username VARCHAR(100),
                password VARCHAR(100),
                protocol VARCHAR(10) NOT NULL DEFAULT 'http',
                is_active BOOLEAN NOT NULL DEFAULT TRUE,
                last_used TIMESTAMPTZ,
                last_success TIMESTAMPTZ,
                failure_count INTEGER NOT NULL DEFAULT 0,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            -- Create indexes
            CREATE INDEX IF NOT EXISTS idx_steam_apps_type ON steam_apps(type);
            CREATE INDEX IF NOT EXISTS idx_steam_apps_release_date ON steam_apps(release_date);
            CREATE INDEX IF NOT EXISTS idx_steam_apps_metacritic ON steam_apps(metacritic_score);
            
            CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_app_lang ON steam_app_localizations(app_id, language_code);
            CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_name ON steam_app_localizations USING GIN(name gin_trgm_ops);
            
            CREATE INDEX IF NOT EXISTS idx_steam_app_genres_app_id ON steam_app_genres(app_id);
            CREATE INDEX IF NOT EXISTS idx_steam_app_genres_lang ON steam_app_genres(language_code);
            
            CREATE INDEX IF NOT EXISTS idx_steam_app_categories_app_id ON steam_app_categories(app_id);
            CREATE INDEX IF NOT EXISTS idx_steam_app_categories_lang ON steam_app_categories(language_code);
            
            CREATE INDEX IF NOT EXISTS idx_steam_app_tags_app_id ON steam_app_tags(app_id);
            CREATE INDEX IF NOT EXISTS idx_steam_app_tags_lang ON steam_app_tags(language_code);
            CREATE INDEX IF NOT EXISTS idx_steam_app_tags_name ON steam_app_tags(tag_name);
            
            CREATE INDEX IF NOT EXISTS idx_processing_progress_status ON processing_progress(status);
        ";

        await connection.ExecuteAsync(schemaSql);
        _logger.LogInformation("Database schema initialized");
    }

    public async Task<bool> AppExistsAsync(long appId, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "SELECT EXISTS(SELECT 1 FROM steam_apps WHERE id = @AppId)";
        return await connection.ExecuteScalarAsync<bool>(sql, new { AppId = appId });
    }

    public async Task SaveAppAsync(SteamApp app, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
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
                updated_at = NOW()
        ";

        await connection.ExecuteAsync(sql, app);
    }

    public async Task SaveLocalizationAsync(SteamAppLocalization localization, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO steam_app_localizations (app_id, language_code, name, short_description, 
                                                  about_the_game, supported_languages, website,
                                                  pc_requirements, mac_requirements, linux_requirements,
                                                  legal_notice, created_at, updated_at)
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
                updated_at = NOW()
        ";

        await connection.ExecuteAsync(sql, localization);
    }

    public async Task SaveGenresAsync(IEnumerable<SteamAppGenre> genres, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO steam_app_genres (app_id, language_code, genre_id, genre_name)
            VALUES (@AppId, @LanguageCode, @GenreId, @GenreName)
            ON CONFLICT (app_id, language_code, genre_id) DO NOTHING
        ";

        foreach (var genre in genres)
        {
            await connection.ExecuteAsync(sql, genre);
        }
    }

    public async Task SaveCategoriesAsync(IEnumerable<SteamAppCategory> categories, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO steam_app_categories (app_id, language_code, category_id, category_name)
            VALUES (@AppId, @LanguageCode, @CategoryId, @CategoryName)
            ON CONFLICT (app_id, language_code, category_id) DO NOTHING
        ";

        foreach (var category in categories)
        {
            await connection.ExecuteAsync(sql, category);
        }
    }

    public async Task SaveTagsAsync(IEnumerable<SteamAppTag> tags, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO steam_app_tags (app_id, language_code, tag_name, tag_count)
            VALUES (@AppId, @LanguageCode, @TagName, @TagCount)
            ON CONFLICT (app_id, language_code, tag_name) DO UPDATE SET
                tag_count = EXCLUDED.tag_count
        ";

        foreach (var tag in tags)
        {
            await connection.ExecuteAsync(sql, tag);
        }
    }

    public async Task<(long totalApps, long processedApps)> GetProgressAsync(CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string totalSql = "SELECT COUNT(*) FROM steam_apps";
        const string processedSql = @"
            SELECT COUNT(DISTINCT app_id) FROM steam_app_localizations
        ";

        var total = await connection.ExecuteScalarAsync<long>(totalSql);
        var processed = await connection.ExecuteScalarAsync<long>(processedSql);

        return (total, processed);
    }

    public async Task<bool> LocalizationExistsAsync(long appId, string languageCode, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT EXISTS(SELECT 1 FROM steam_app_localizations WHERE app_id = @AppId AND language_code = @LanguageCode)
        ";

        return await connection.ExecuteScalarAsync<bool>(sql, new { AppId = appId, LanguageCode = languageCode });
    }

    public async Task MarkProcessingCompleteAsync(long appId, string languageCode, CancellationToken cancellationToken)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO processing_progress (app_id, language_code, status, completed_at)
            VALUES (@AppId, @LanguageCode, 'completed', NOW())
            ON CONFLICT (app_id, language_code) DO UPDATE SET
                status = 'completed',
                completed_at = NOW()
        ";

        await connection.ExecuteAsync(sql, new { AppId = appId, LanguageCode = languageCode });
    }
}
