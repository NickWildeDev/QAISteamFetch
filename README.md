# Steam Game Catalog Fetcher

A production-ready .NET 8 console application (Worker Service) that fetches the complete Steam games catalog via official Steam Web API and stores it in PostgreSQL database.

## Features

- **Background Service**: Long-running operation using BackgroundService pattern
- **Multi-language Support**: Fetches app details in multiple languages
- **Proxy Management**: Intelligent proxy rotation with health monitoring
- **Database Storage**: PostgreSQL with optimized schema for Steam data
- **Resumable Processing**: Skips already processed apps/languages on restart
- **Robust Error Handling**: Graceful handling of API failures and malformed responses
- **Memory Efficient**: Stream processing to handle large datasets

## Architecture

- **SteamApiClient**: Typed client with proxy rotation and language support
- **ProxyMiddleware**: DelegatingHandler for HttpClient that injects proxy
- **DatabaseRepository**: Dapper-based operations with connection pooling
- **LocalizationService**: Orchestrates multi-language fetching
- **AppProcessor**: Business logic: fetch → transform → store
- **Worker**: BackgroundService with cancellation token support

## Tech Stack

- .NET 8 (C# 12)
- PostgreSQL with Npgsql + Dapper
- Serilog for structured logging
- Polly for resilience patterns
- HttpClient with custom proxy rotation middleware

## Database Schema

The application creates the following tables:

- `steam_apps`: Main metadata (id, type, is_free, images, release_date, etc.)
- `steam_app_localizations`: Language-specific data (name, description, requirements, etc.)
- `steam_app_genres`: Normalized genre data per app/language
- `steam_app_categories`: Normalized category data per app/language
- `steam_app_tags`: Normalized tag data per app/language
- `proxies`: Proxy pool management

## Configuration

The application uses `appsettings.json` for configuration:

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
    "ProxyListPath": "proxies.txt",
    "UseSystemProxy": false
  },
  "ConnectionStrings": {
    "Postgres": "Host=localhost;Port=5432;Database=steam_catalog;Username=postgres;Password=password"
  }
}
```

## Proxy Configuration

The application supports proxy rotation to avoid IP bans. Proxies can be configured in several ways:

1. **File-based**: List proxies in `proxies.txt` with format:
   - `host:port` for simple proxies
   - `host:port:username:password` for authenticated proxies

2. **Multiple Strategies**:
   - Round-robin (default)
   - Random selection
   - Least-used selection

Example proxy format in `proxies.txt`:
```
# Simple proxy
127.0.0.1:8080

# Authenticated proxy
proxy.example.com:8080:username:password
```

## Setup Instructions

1. **Install Dependencies**
   ```bash
   dotnet restore
   ```

2. **Configure PostgreSQL**
   - Install and start PostgreSQL server
   - Update connection string in `appsettings.json`
   - The application will automatically create tables on first run

3. **Configure Proxies (Optional)**
   - Copy `proxies.txt.example` to `proxies.txt`
   - Add your proxy list in the required format
   - Adjust proxy settings in `appsettings.json`

4. **Run the Application**
   ```bash
   dotnet run
   ```

## Running with Docker

The application includes Docker support:

```bash
# Build and run with docker-compose
docker-compose up --build
```

## Development vs Production

- **Development**: Uses fewer languages, slower request rate, direct connections
- **Production**: Full language support, optimized request rate, proxy rotation enabled

## Performance Tuning Tips

- Adjust `BatchSize` and `RequestDelayMs` based on your network and API limits
- Monitor proxy performance and rotate strategies as needed
- Use connection pooling for database operations
- Consider implementing caching for frequently accessed data

## Troubleshooting

- **API Rate Limits**: Increase `RequestDelayMs` in configuration
- **Proxy Failures**: Check proxy authentication and availability
- **Database Issues**: Ensure PostgreSQL is running and connection string is correct
- **Memory Usage**: Monitor batch sizes and adjust as needed

## Logging

The application uses Serilog for structured logging:
- Console output for real-time monitoring
- Rolling file logs for historical analysis
- Detailed context for debugging (app IDs, languages, proxy info)

## Error Handling

- Partial failures are handled gracefully (invalid apps are skipped)
- Connection failures trigger proxy rotation
- Malformed JSON responses are logged and skipped
- Circuit breaker patterns prevent cascading failures