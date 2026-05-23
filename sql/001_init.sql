-- PostgreSQL schema for Steam Catalog Fetcher

-- Table for storing basic app information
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

-- Table for storing localized app information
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

-- Table for storing app genres
CREATE TABLE IF NOT EXISTS steam_app_genres (
    id BIGSERIAL PRIMARY KEY,
    app_id BIGINT REFERENCES steam_apps(id),
    language_code VARCHAR(10),
    genre_id INTEGER,
    genre_name TEXT,
    UNIQUE (app_id, language_code, genre_id)
);

-- Table for storing app categories
CREATE TABLE IF NOT EXISTS steam_app_categories (
    id BIGSERIAL PRIMARY KEY,
    app_id BIGINT REFERENCES steam_apps(id),
    language_code VARCHAR(10),
    category_id INTEGER,
    category_name TEXT,
    UNIQUE (app_id, language_code, category_id)
);

-- Table for storing app tags
CREATE TABLE IF NOT EXISTS steam_app_tags (
    id BIGSERIAL PRIMARY KEY,
    app_id BIGINT REFERENCES steam_apps(id),
    language_code VARCHAR(10),
    tag_name TEXT,
    tag_count INTEGER,
    UNIQUE (app_id, language_code, tag_name)
);

-- Table for managing proxy pool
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

-- Create indexes for better performance
CREATE INDEX IF NOT EXISTS idx_steam_apps_type ON steam_apps(type);
CREATE INDEX IF NOT EXISTS idx_steam_apps_release_date ON steam_apps(release_date);
CREATE INDEX IF NOT EXISTS idx_steam_apps_metacritic_score ON steam_apps(metacritic_score);
CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_app_lang ON steam_app_localizations(app_id, language_code);
CREATE INDEX IF NOT EXISTS idx_steam_app_genres_app_lang ON steam_app_genres(app_id, language_code);
CREATE INDEX IF NOT EXISTS idx_steam_app_categories_app_lang ON steam_app_categories(app_id, language_code);
CREATE INDEX IF NOT EXISTS idx_steam_app_tags_app_lang_tag ON steam_app_tags(app_id, language_code, tag_name);

-- Optional: Create GIN index for full-text search on names
-- CREATE EXTENSION IF NOT EXISTS pg_trgm;
-- CREATE INDEX idx_steam_app_localizations_name_gin ON steam_app_localizations USING gin(name gin_trgm_ops);