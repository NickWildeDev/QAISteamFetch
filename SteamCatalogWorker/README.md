# Steam Catalog Worker

A production-ready .NET 8 console application (Worker Service) that fetches the complete Steam games catalog via the official Steam Web API and stores it in a PostgreSQL database with multi-language support.

## Features

- **Complete Steam Catalog**: Fetches all apps from Steam API (~100k+ apps)
- **Multi-Language Support**: Stores game data in multiple languages (English, Russian, Chinese, Japanese, German, French, Spanish, Portuguese, etc.)
- **Proxy Rotation**: Built-in proxy management with automatic rotation to avoid rate limiting
- **Resume Capability**: Can resume processing from where it left off on restart
- **Structured Logging**: Serilog-based logging with file and console output
- **Docker Support**: Ready-to-use Dockerfile and docker-compose configuration
- **High Performance**: Uses Dapper for lightweight, fast database operations

## Architecture

```
┌─────────────────────┐     ┌──────────────────┐     ┌─────────────────┐
│   Steam API         │────▶│  SteamApiClient  │────▶│  ProxyRotator   │
│   (api.steampowered)│     │  + Middleware    │     │  + ProxyPool    │
└─────────────────────┘     └──────────────────┘     └─────────────────┘
                                                           │
                                                           ▼
┌─────────────────────┐     ┌──────────────────┐     ┌─────────────────┐
│   PostgreSQL        │◀────│  DatabaseRepo    │◀────│  AppProcessor   │
│   Database          │     │  (Dapper)        │     │  + Localization │
└─────────────────────┘     └──────────────────┘     └─────────────────┘
```

## Prerequisites

- .NET 8 SDK
- PostgreSQL 14+
- (Optional) Proxy server(s) for rate limiting avoidance

## Quick Start

### 1. Clone and Configure

```bash
cd SteamCatalogWorker

# Copy and edit configuration
cp appsettings.json appsettings.local.json
# Edit appsettings.local.json with your database connection string
```

### 2. Set up PostgreSQL

```bash
# Create database
createdb steam_catalog

# Run schema initialization
psql -d steam_catalog -f 001_init.sql
```

Or use Docker Compose:

```bash
docker-compose up -d postgres
```

### 3. Configure Proxies (Optional)

```bash
# Copy proxy example and add your proxies
cp proxies.txt.example proxies.txt
# Edit proxies.txt with your proxy list
```

**Proxy Format:**
```
# Simple format
host:port
host:port:username:password

# With protocol
http://host:port
socks5://host:port:user:pass
```

### 4. Run the Application

```bash
# Development mode
dotnet run

# Production mode
dotnet run --configuration Release

# Or with Docker Compose
docker-compose up --build
```

## Configuration

### appsettings.json

```json
{
  "SteamApi": {
    "BaseUrl": "https://api.steampowered.com",
    "StoreBaseUrl": "https://store.steampowered.com",
    "Languages": ["english", "russian", "simplified_chinese", "japanese", "german", "french", "spanish", "brazilian"],
    "RequestDelayMs": 200,
    "BatchSize": 20,
    "MaxRetries": 3,
    "TimeoutSeconds": 30
  },
  "Proxy": {
    "Enabled": true,
    "RotationStrategy": "roundrobin",
    "MaxFailuresBeforeBan": 3,
    "BanDurationMinutes": 60,
    "HealthCheckIntervalSeconds": 300,
    "ProxyListPath": "proxies.txt"
  },
  "ConnectionStrings": {
    "Postgres": "Host=localhost;Port=5432;Database=steam_catalog;Username=postgres;Password=postgres"
  }
}
```

### Supported Languages

Full list of supported language codes:
- `english`, `russian`, `simplified_chinese` (schinese), `traditional_chinese` (tchinese)
- `japanese`, `korean` (koreana), `thai`
- `bulgarian`, `czech`, `danish`, `german`, `greek`
- `spanish`, `french`, `italian`, `dutch`
- `hungarian`, `norwegian`, `polish`, `portuguese`, `brazilian`
- `romanian`, `finnish`, `swedish`, `turkish`
- `vietnamese`, `ukrainian`, `arabic`

## Database Schema

### Tables

| Table | Description |
|-------|-------------|
| `steam_apps` | Main app metadata (type, price, platforms, etc.) |
| `steam_app_localizations` | Language-specific data (name, description) |
| `steam_app_genres` | Game genres per language |
| `steam_app_categories` | Game categories/features per language |
| `steam_app_tags` | User-generated tags per language |
| `processing_progress` | Tracks processing for resume capability |
| `proxies` | Proxy pool management |

### Sample Queries

```sql
-- Get all games with their English names
SELECT a.id, l.name, a.release_date, a.is_free
FROM steam_apps a
JOIN steam_app_localizations l ON a.id = l.app_id
WHERE l.language_code = 'english'
ORDER BY a.id DESC
LIMIT 100;

-- Find games by name (full-text search)
SELECT * FROM steam_app_localizations
WHERE name ILIKE '%witcher%'
AND language_code = 'english';

-- Get games with Metacritic score > 90
SELECT a.id, l.name, a.metacritic_score
FROM steam_apps a
JOIN steam_app_localizations l ON a.id = l.app_id
WHERE a.metacritic_score > 90
AND l.language_code = 'english';

-- Count localizations per language
SELECT language_code, COUNT(*) as count
FROM steam_app_localizations
GROUP BY language_code;
```

## Proxy Management

### Getting Free Proxies

Free proxy sources (use at your own risk):
```bash
# Download from public lists
curl https://raw.githubusercontent.com/TheSpeedX/PROXY-List/master/http.txt >> proxies.txt
curl https://api.proxyscrape.com/v2/?request=get&protocol=http&timeout=10000 >> proxies.txt
```

### Paid Proxy Providers (Recommended for Production)

- [Bright Data](https://brightdata.com/)
- [Smartproxy](https://smartproxy.com/)
- [Oxylabs](https://oxylabs.io/)
- [IPRoyal](https://iproyal.com/)

### Proxy Rotation Strategy

The application uses round-robin rotation with health monitoring:

1. Proxies are loaded from `proxies.txt` on startup
2. Each request uses the next available proxy
3. Failed requests increment failure counter
4. Proxies with too many failures are temporarily banned
5. Health checks run periodically to re-enable proxies

## Performance Tuning

### For Faster Processing

1. **Increase batch size** (more memory usage):
   ```json
   "SteamApi": {
     "BatchSize": 50
   }
   ```

2. **Reduce delay** (risk of rate limiting):
   ```json
   "SteamApi": {
     "RequestDelayMs": 50
   }
   ```

3. **Add more proxies** for better distribution

4. **Use SSD storage** for PostgreSQL

### Memory Optimization

The application processes apps in batches to minimize memory usage. Default settings should work with < 500MB RAM.

## Troubleshooting

### Common Issues

**1. Connection refused to PostgreSQL**
```
Ensure PostgreSQL is running and connection string is correct
docker-compose ps  # Check container status
```

**2. Rate limiting from Steam API**
```
- Enable proxy rotation
- Increase RequestDelayMs
- Reduce BatchSize
```

**3. Out of memory**
```
- Reduce BatchSize in configuration
- Ensure system has sufficient RAM (2GB+ recommended)
```

**4. Slow processing**
```
- Add more proxies
- Increase BatchSize
- Use faster disk (SSD)
- Check network connectivity
```

**5. JSON parsing errors**
```
Some apps have malformed responses - these are logged and skipped
Check logs/ directory for detailed error information
```

### Logs

Logs are written to:
- Console (stdout)
- `logs/log-YYYYMMDD.txt` (daily rolling files)

Log levels:
- `Debug`: Detailed request/response info
- `Information`: Progress updates
- `Warning`: Non-critical issues
- `Error`: Failures requiring attention

## Monitoring Progress

The application logs progress every 50 apps:

```
Progress: 500/100000 apps (0.5%) - Success: 450, Skipped: 50 - Rate: 120.5 apps/min - ETA: 13:45:00
```

To check database progress manually:

```sql
-- Total apps stored
SELECT COUNT(*) FROM steam_apps;

-- Localizations per language
SELECT language_code, COUNT(*) 
FROM steam_app_localizations 
GROUP BY language_code;

-- Processing status
SELECT status, COUNT(*) 
FROM processing_progress 
GROUP BY status;
```

## Graceful Shutdown

Press `Ctrl+C` to gracefully stop the application. Current progress is saved and will resume on restart.

## Docker Deployment

### Build and Run

```bash
# Build image
docker build -t steam-catalog-worker .

# Run with existing database
docker run -d \
  -e ConnectionStrings__Postgres="Host=db-host;Database=steam_catalog;Username=user;Password=pass" \
  -v $(pwd)/logs:/app/logs \
  steam-catalog-worker
```

### Docker Compose

```bash
# Start all services
docker-compose up -d

# View logs
docker-compose logs -f steam-catalog-worker

# Stop services
docker-compose down
```

## License

This project is provided as-is for educational purposes. Steam is a trademark of Valve Corporation.

## Contributing

Contributions are welcome! Please ensure:
- Code follows C# 12 conventions
- All changes are tested
- Documentation is updated

## Support

For issues or questions:
1. Check the troubleshooting section
2. Review logs in `logs/` directory
3. Verify configuration in `appsettings.json`
