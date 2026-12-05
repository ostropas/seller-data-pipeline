# Seller Data Pipeline

A .NET data pipeline that collects seller data from the **Ozon** and **Wildberries** marketplace APIs (plus **MPStats** price data) and stores it in **PostgreSQL** for analytics and reporting.

It was built and run in production in 2023–2024 to give marketplace sellers one place to analyse orders, sales, stocks, deliveries, financial reports and advertising campaigns across both marketplaces. The repository was republished in 2026 with a cleaned history (credentials and client data removed).

## What it collects

| Source | Command group | Data | Tables |
|---|---|---|---|
| Ozon | `OzonStock` | Stock levels per warehouse | `ozon_stocks` |
| Ozon | `OzonDelivery` | FBO postings for the last 60 days, with analytics and financial data | `ozon_products`, `ozon_delivery_*`, `ozon_financial_product` |
| Ozon | `OzonDailyDelivery` | FBO postings for the last day | `ozon_daily_*` |
| Ozon | `OzonAnalytics` | Daily product analytics metrics | `ozon_analytics` |
| Ozon | `OzonOrder` | Supply orders and their items | `ozon_supply_orders`, `ozon_order_supply_*` |
| Ozon | `OzonPosting` | Postings report (CSV export from the Ozon reports API) | `ozon_posting_main` |
| Wildberries | `WbStock` | Stock levels | `wb_stocks` |
| Wildberries | `WbOrder` | Orders for the last 60 days, de-duplicated by `srid` | `wb_orders` |
| Wildberries | `WbSale` | Sales for the last 60 days | `wb_sales` |
| Wildberries | `WbReport` | Detailed weekly sales report (realization report) | `wb_reports` |
| Wildberries | `WbCampaign` | Advertising campaigns with daily statistics | `wb_campaigns*` |
| Wildberries | `WbNmReport` | Product card statistics (views, cart, orders, conversions) | `wb_nm_*` |
| MPStats | `WbPrices` | Price data for the sellers listed in `WbSettings:MpStatSellers` | `wb_mp_stat_prices` |

## Architecture

```mermaid
flowchart LR
    CLI["Console app<br/>(run on a schedule)"] --> EXEC["Commands executor<br/>(groups run in parallel)"]
    EXEC --> OZ["Ozon commands"]
    EXEC --> WB["Wildberries commands"]
    OZ --> OZC["OzonApiClient"]
    WB --> WBC["WB API clients<br/>(statistics, analytics, advert, MPStats)"]
    OZC --> OZAPI[("Ozon Seller API")]
    WBC --> WBAPI[("Wildberries / MPStats APIs")]
    OZ --> DB[("PostgreSQL<br/>EF Core")]
    WB --> DB
```

- **Commands** (`ICommand`): one per dataset. Each command has a group name; groups run in parallel, commands inside a group run one after another.
- **API clients** wrap the marketplace HTTP APIs with typed `HttpClient`s, paging and retries.
- **Persistence**: EF Core with Npgsql and snake_case naming; three contexts (`OzonContext`, `WbContext`, `ConfigurableContext`), each with its own migrations.

### Two run modes

- **Single store**: API keys come from `config.json`. Every command whose keys are present is registered.
- **Multi-store ("configurable")**: if `Configurable:ConnectionString` is set, store credentials are read from the `ozon_tokens` and `wb_tokens` tables and stock data is collected for every store and store group in one run.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 14+
- API keys for the marketplaces you want to collect (Ozon Seller API, Wildberries statistics / analytics / advert APIs, MPStats)

### 1. Configure

```bash
cp config.example.json config.json
```

`config.json` is git-ignored. Single-store mode uses these keys (optional sections can be left out, and the matching commands are then skipped):

```json
{
  "StoreId": "my-store",
  "OzonSettings": {
    "ClientId": "<ozon-client-id>",
    "ApiKey": "<ozon-api-key>",
    "ConnectionString": "Host=localhost;Port=5432;Database=marketplace;Username=marketplace;Password=<password>"
  },
  "WbSettings": {
    "AuthKey": "<wb-statistics-token>",
    "SuppliersApiKey": "<wb-analytics-token, optional>",
    "AdvertApiKey": "<wb-advert-token, optional>",
    "MpStatApiKey": "<mpstats-token, optional>",
    "MpStatSellers": [ "<seller name as shown on Wildberries>" ],
    "ConnectionString": "Host=localhost;Port=5432;Database=marketplace;Username=marketplace;Password=<password>"
  }
}
```

`MpStatSellers` lists the sellers whose prices the `WbPrices` command collects from MPStats; it is used only when `MpStatApiKey` is set.

For multi-store mode, `config.example.json` shows the single `Configurable:ConnectionString` setting.

### 2. Create the database schema

The EF Core design-time factories read the connection string from an environment variable:

```bash
dotnet tool install --global dotnet-ef
export MARKETPLACE_DB_CONNECTION="Host=localhost;Port=5432;Database=marketplace;Username=marketplace;Password=<password>"
dotnet ef database update --context OzonContext
dotnet ef database update --context WbContext
```

For multi-store mode, run the same command with `--context ConfigurableContext` against the configuration database.

### 3. Run

```bash
dotnet run -c Release -- config.json
```

Run only some command groups by passing them as a second argument, separated by `;`:

```bash
dotnet run -c Release -- config.json "OzonStock;WbStock"
```

The app runs once and exits, so in production it is started by a scheduler (cron or a CI/CD agent). Debug builds use an in-memory database, so data is written to PostgreSQL only from Release builds.

## Project structure

```
ApiClients/        HTTP clients for Ozon, Wildberries and MPStats
Ozon/              Ozon commands, models and OzonContext
WB/                Wildberries commands, models and WbContext
Configurable/      Multi-store mode: token tables and ConfigurableContext
Migrations/        EF Core migrations, one folder per context
Program.cs         Composition root and commands executor
```

## Known limitations and roadmap

This is the original production code, being improved step by step:

- [x] Upgrade to .NET 10 LTS, warning-free build with nullable reference types enforced
- [ ] Typed options (`IOptions<T>`) with validation instead of string configuration keys
- [ ] HTTP resilience with `Microsoft.Extensions.Http.Resilience` (backoff, rate limits) instead of the hand-written retry loop
- [ ] Exceptions instead of `null` for failed API calls, and structured logging
- [ ] Idempotent loads (upserts) and removal of the per-row lookups in some commands
- [ ] Unit and integration tests, GitHub Actions CI and a Docker Compose setup

Current limitations: the weekly Wildberries report runs only on Tuesdays (hardcoded), and some commands append rows rather than upserting them.

## License

[MIT](LICENSE)
