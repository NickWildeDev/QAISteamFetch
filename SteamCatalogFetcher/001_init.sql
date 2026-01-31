-- Steam Catalog Database Schema

-- Table "steam_apps" (main metadata):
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

-- Table "steam_app_localizations" (language-specific data):
CREATE TABLE IF NOT EXISTS steam_app_localizations (
    id BIGSERIAL PRIMARY KEY,
    app_id BIGINT REFERENCES steam_apps(id),
    language_code VARCHAR(10), -- 'english', 'russian', etc.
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

-- Table "steam_app_genres" (normalized):
CREATE TABLE IF NOT EXISTS steam_app_genres (
    id BIGSERIAL PRIMARY KEY,
    app_id BIGINT REFERENCES steam_apps(id),
    language_code VARCHAR(10),
    genre_id INTEGER,
    genre_name TEXT,
    UNIQUE(app_id, language_code, genre_id)
);

-- Table "steam_app_categories" (normalized):
CREATE TABLE IF NOT EXISTS steam_app_categories (
    id BIGSERIAL PRIMARY KEY,
    app_id BIGINT REFERENCES steam_apps(id),
    language_code VARCHAR(10),
    category_id INTEGER,
    category_name TEXT,
    UNIQUE(app_id, language_code, category_id)
);

-- Table "steam_app_tags" (normalized):
CREATE TABLE IF NOT EXISTS steam_app_tags (
    id BIGSERIAL PRIMARY KEY,
    app_id BIGINT REFERENCES steam_apps(id),
    language_code VARCHAR(10),
    tag_name TEXT,
    tag_count INTEGER,
    UNIQUE(app_id, language_code, tag_name)
);

-- Table "proxies" (proxy pool management):
CREATE TABLE IF NOT EXISTS proxies (
    id BIGSERIAL PRIMARY KEY,
    host VARCHAR(50),
    port INTEGER,
    username VARCHAR(100) NULL,
    password VARCHAR(100) NULL,
    protocol VARCHAR(10) DEFAULT 'http', -- 'http', 'https', 'socks4', 'socks5'
    is_active BOOLEAN DEFAULT TRUE,
    last_used TIMESTAMP WITH TIME ZONE NULL,
    last_success TIMESTAMP WITH TIME ZONE NULL,
    failure_count INTEGER DEFAULT 0,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- INDEXES:
-- steam_apps: id (PK), type, release_date, metacritic_score
CREATE INDEX IF NOT EXISTS idx_steam_apps_type ON steam_apps(type);
CREATE INDEX IF NOT EXISTS idx_steam_apps_release_date ON steam_apps(release_date);
CREATE INDEX IF NOT EXISTS idx_steam_apps_metacritic ON steam_apps(metacritic_score);

-- steam_app_localizations: app_id + language_code (composite), name (gin trgm)
CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_app_lang ON steam_app_localizations(app_id, language_code);
CREATE INDEX IF NOT EXISTS idx_steam_app_localizations_name_gin ON steam_app_localizations USING gin(to_tsvector('english', name));

-- steam_app_genres: app_id, language_code
CREATE INDEX IF NOT EXISTS idx_steam_app_genres_app_lang ON steam_app_genres(app_id, language_code);

-- steam_app_categories: app_id, language_code
CREATE INDEX IF NOT EXISTS idx_steam_app_categories_app_lang ON steam_app_categories(app_id, language_code);

-- steam_app_tags: app_id, language_code, tag_name
CREATE INDEX IF NOT EXISTS idx_steam_app_tags_app_lang_tag ON steam_app_tags(app_id, language_code, tag_name);

-- Enable extension for text search if needed
CREATE EXTENSION IF NOT EXISTS pg_trgm;