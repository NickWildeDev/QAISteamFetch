# Steam Catalog Fetcher

A production-ready .NET 8 console application (Worker Service) that fetches the complete Steam games catalog via official Steam Web API and stores it in PostgreSQL database.

## Features

- **Multi-language Support**: Fetches Steam game details in 27+ languages
- **Proxy Rotation**: Intelligent proxy management with automatic rotation and health checks
- **Resume Capability**: Skips already processed apps/languages on restart
- **Robust Error Handling**: Graceful handling of partial failures and network issues
- **Efficient Processing**: Batch processing with configurable sizes
- **Structured Logging**: Comprehensive logging with Serilog
- **Database Optimization**: Optimized PostgreSQL schema with proper indexing

## Architecture

- **BackgroundService**: Long-running worker pattern implementation
- **HttpClient with Proxy Middleware**: Custom proxy rotation and injection
- **Dapper + Npgsql**: High-performance database operations
- **Dependency Injection**: Clean architecture with proper service registration
- **Configurable**: Extensive configuration via appsettings.json

## Prerequisites

- .NET 8 SDK
- PostgreSQL database
- Optional: Proxy list for avoiding rate limits

## Setup Instructions

### 1. Clone and Navigate
```bash
git clone <repository-url>
cd SteamCatalogFetcher
```

### 2. Database Setup
Make sure you have PostgreSQL running and update the connection string in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "Postgres": "Host=localhost;Port=5432;Database=steam_catalog;Username=your_user;Password=your_password"
  }
}
```

### 3. Proxy Configuration (Optional)
If you want to use proxies to avoid rate limits:
1. Copy `proxies.txt.example` to `proxies.txt`
2. Add your proxies in the format: `host:port` or `host:port:username:password`
3. Ensure `Proxy.Enabled` is set to `true` in config

### 4. Run the Application

#### Direct Execution:
```bash
dotnet run
```

#### Using Docker:
```bash
# Build and run with Docker Compose
docker-compose up --build

# Or run just the app after starting PostgreSQL separately
docker-compose up postgres  # In one terminal
dotnet run  # In another terminal
```

## Configuration Options

### Steam API Settings
- `SteamApi.BaseUrl`: Base URL for Steam API (default: https://api.steampowered.com)
- `SteamApi.StoreBaseUrl`: Base URL for Steam Store API (default: https://store.steampowered.com)
- `SteamApi.Languages`: List of languages to fetch (default: all supported languages)
- `SteamApi.RequestDelayMs`: Delay between requests in milliseconds (default: 200)
- `SteamApi.BatchSize`: Number of apps to process in each batch (default: 20)
- `SteamApi.MaxRetries`: Maximum retry attempts per request (default: 3)
- `SteamApi.TimeoutSeconds`: Request timeout in seconds (default: 30)

### Proxy Settings
- `Proxy.Enabled`: Whether to use proxies (default: true)
- `Proxy.RotationStrategy`: Strategy for proxy rotation (roundrobin, random, leastused)
- `Proxy.MaxFailuresBeforeBan`: Max failures before marking proxy as inactive (default: 3)
- `Proxy.BanDurationMinutes`: Duration to ban failed proxies in minutes (default: 60)
- `Proxy.HealthCheckIntervalSeconds`: Interval for health checking proxies (default: 300)
- `Proxy.ProxyListPath`: Path to proxy list file (default: proxies.txt)
- `Proxy.UseSystemProxy`: Whether to use system proxy (default: false)

## Database Schema

The application creates the following tables:

- `steam_apps`: Main app metadata (ID, type, release date, price, etc.)
- `steam_app_localizations`: Language-specific data (name, description, requirements)
- `steam_app_genres`: Normalized genre information per language
- `steam_app_categories`: Normalized category information per language
- `steam_app_tags`: Normalized tag information per language
- `proxies`: Proxy pool management table

## How to Get Free/Public Proxies

1. **Public Proxy Lists**:
   - Check sites like `free-proxy-list.net`
   - GitHub repositories with proxy lists
   - Public proxy APIs

2. **Proxy Testing**:
   - Test proxies using tools like `curl` or online proxy checkers
   - Consider proxy speed and reliability

3. **Proxy Format**:
   ```
   # Single line per proxy
   # Format: host:port or host:port:username:password
   127.0.0.1:8080
   proxy.example.com:3128:user:pass
   ```

## Proxy Rotation Strategy Explanation

- **Round Robin**: Distributes requests evenly across all active proxies
- **Random**: Selects random active proxies for each request
- **Least Used**: Prioritizes proxies with fewer recent uses

## Performance Tuning Tips

1. **Increase Batch Size**: Higher values (e.g., 50-100) for faster processing but higher memory usage
2. **Adjust Request Delays**: Lower delays for faster processing but risk of rate limiting
3. **Multiple Proxy Sources**: More diverse proxies reduce blocking probability
4. **Database Connection Pooling**: Ensure adequate connection pooling for high throughput

## Troubleshooting Guide

### Common Issues:
- **Rate Limiting**: Increase request delays or use more proxies
- **Connection Timeouts**: Adjust timeout settings or proxy configurations
- **Database Errors**: Verify PostgreSQL connection and permissions
- **Memory Issues**: Reduce batch size for systems with limited RAM

### Logging:
- Check `logs/` directory for detailed application logs
- Look for specific error messages related to proxy failures or API issues
- Monitor database connection status

### Health Checks:
- Verify PostgreSQL is accessible
- Confirm proxy credentials and connectivity
- Check internet connectivity and firewall rules

## Non-Functional Requirements Satisfied

- ✅ Resume capability: Skips already processed appids + languages on restart
- ✅ Progress logging every 50 apps with language breakdown
- ✅ Handles 50k+ apps × 8 languages = 400k+ requests efficiently
- ✅ Graceful shutdown on Ctrl+C (save progress)
- ✅ Idempotent writes (ON CONFLICT DO UPDATE for localizations)
- ✅ Detailed error logging with appid + language + proxy context
- ✅ Memory-efficient processing (stream results, don't load all apps in memory)

## License

MIT License - See LICENSE file for details.