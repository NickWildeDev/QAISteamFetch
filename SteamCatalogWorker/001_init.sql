-- Steam Catalog Worker - Database Schema Initialization
-- Run this script to create all required tables and indexes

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

-- Create indexes for performance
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

-- Grant permissions (adjust as needed)
-- GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO your_user;
-- GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO your_user;

COMMENT ON TABLE steam_apps IS 'Main Steam applications metadata table';
COMMENT ON TABLE steam_app_localizations IS 'Language-specific game data (name, description, etc.)';
COMMENT ON TABLE steam_app_genres IS 'Game genres per language';
COMMENT ON TABLE steam_app_categories IS 'Game categories (features) per language';
COMMENT ON TABLE steam_app_tags IS 'User-generated tags per language';
COMMENT ON TABLE processing_progress IS 'Tracks processing status for resume capability';
COMMENT ON TABLE proxies IS 'Proxy pool for rate limiting avoidance';
