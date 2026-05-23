FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app

# Install dependencies for Npgsql (libgssapi-krb5-2 for Kerberos support)
RUN apt-get update && apt-get install -y \
    libicu-dev \
    && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies
COPY ["SteamCatalogWorker.csproj", "./"]
RUN dotnet restore "SteamCatalogWorker.csproj"

# Copy everything else and build
COPY . .
RUN dotnet build "SteamCatalogWorker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SteamCatalogWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Create logs directory
RUN mkdir -p /app/logs

# Set environment variables
ENV DOTNET_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:0

# Run as non-root user for security
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser:appuser /app
USER appuser

ENTRYPOINT ["dotnet", "SteamCatalogWorker.dll"]
