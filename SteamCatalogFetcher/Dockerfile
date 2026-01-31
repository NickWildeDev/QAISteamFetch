# Use the official .NET SDK image to build the application
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy csproj and restore dependencies
COPY *.csproj ./
RUN dotnet restore

# Copy everything else and build
COPY . ./
RUN dotnet publish -c Release -o out

# Build runtime image
FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app/out .

# Create logs directory
RUN mkdir -p logs

# Expose port if needed for health checks (though this is a console app)
EXPOSE 80

ENTRYPOINT ["dotnet", "SteamCatalogFetcher.dll"]