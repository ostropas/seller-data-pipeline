FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/MarketplaceAnalytics/MarketplaceAnalytics.csproj src/MarketplaceAnalytics/
RUN dotnet restore src/MarketplaceAnalytics/MarketplaceAnalytics.csproj
COPY src/ src/
RUN dotnet publish src/MarketplaceAnalytics/MarketplaceAnalytics.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
# Npgsql probes GSSAPI on connect; without this library it prints an error on every run.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app ./
# The file logger writes to /app/logs, which the non-root user cannot create.
RUN mkdir logs && chown "$APP_UID" logs
USER $APP_UID
ENTRYPOINT ["dotnet", "MarketplaceAnalytics.dll"]
