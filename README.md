# Seller Data Pipeline

[![CI](https://github.com/ostropas/seller-data-pipeline/actions/workflows/ci.yml/badge.svg)](https://github.com/ostropas/seller-data-pipeline/actions/workflows/ci.yml)

A .NET data pipeline that collects seller data from the **Ozon** and **Wildberries** marketplace APIs (plus **MPStats** price data) and stores it in **PostgreSQL** for analytics and reporting.

It was built and run in production in 2023–2024 to give marketplace sellers one place to analyse orders, sales, stocks, deliveries, financial reports and advertising campaigns across both marketplaces. The repository was republished in 2026 with a cleaned history (credentials and client data removed).

## What it collects

| Source | Command group | Data | Tables |
|---|---|---|---|
| Ozon | `OzonStock` | Stock levels per warehouse | `ozon_stocks` |
| Ozon | `OzonDelivery` | FBO postings for the last 60 days, with analytics and financial data; postings already stored are matched by posting number and get their status, commission and payout updated | `ozon_products`, `ozon_delivery_*`, `ozon_financial_product` |
| Ozon | `OzonDailyDelivery` | FBO postings for the last day | `ozon_daily_*` |
| Ozon | `OzonAnalytics` | Daily product analytics metrics | `ozon_analytics` |
| Ozon | `OzonOrder` | Supply orders and their items | `ozon_supply_orders`, `ozon_order_supply_*` |
| Ozon | `OzonPosting` | Postings report (CSV export from the Ozon reports API) for the last 3 months (UTC); an empty report, a row with the wrong number of columns or a value that does not parse fails the command | `ozon_posting_main` |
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

- **Commands** (`ICommand`): one per dataset. Each command has a group name; groups run in parallel, commands inside a group run one after another. A failed command is logged with its exception and skips the rest of its group; the other groups finish, and the run ends with a summary of what succeeded, failed and was skipped.
- **API clients** wrap the marketplace HTTP APIs with typed `HttpClient`s and paging. Every client, the multi-store ones and the Ozon report download included, sends its requests through one resilience pipeline (`ApiClients/ApiResilience.cs`):
  - 429, 408, 5xx, network errors and attempts that hang are retried up to 5 times with exponential backoff and jitter, starting at 10 seconds; a `Retry-After` header sets the wait instead;
  - 400, 401, 403 and 404 fail at once, so a bad token costs one request, not twenty minutes;
  - an attempt times out after 2 minutes, a call with all its retries after 15; reading a response body is bounded by the client timeout of 17 minutes;
  - POST requests are retried too, so a lost answer to `v1/report/postings/create` makes Ozon build a second, unused report;
  - every call takes the run's cancellation token, so Ctrl+C or SIGTERM stops a request, its pending retries and the wait for an Ozon report at once.

  A call that still fails, a body that is not valid JSON, is empty or is `null`, and an answer that lacks its wrapper (`result`, `rows`, `data`, `cards`) throw an exception that names the endpoint and status, never the query string or the body. An answer that carries an error flag (Ozon report `code` or `error`, Wildberries `nm-report` `error`, MPStats `error`) throws too; its error text is the only clue to the cause, so it is kept, cut to one line of at most 200 characters. The command fails instead of saving an empty or partial list.

  Exceptions, where "no data" really is an empty answer: Wildberries `reportDetailByPeriod` past its last row and `adv/v1/adverts` for a seller without campaigns may answer 204, an empty body or `null`, which read as an empty list; `adv/v1/advert` answering 204 skips that campaign. `WbCampaign` and `WbPrices` save the campaigns and sellers that were read, then fail the command naming the ones that were not.

  The Ozon postings report is polled once a minute, at most 10 times, until its file is ready; an error from Ozon or no file after 10 checks fails the command. The file itself is downloaded without Ozon credentials, and a 403 or 404 on its link fails at once instead of being retried.
- **Persistence**: EF Core with Npgsql and snake_case naming; three contexts (`OzonContext`, `WbContext`, `ConfigurableContext`), each with its own migrations.

### Two run modes

- **Single store**: API keys come from `config.json`. Every command whose keys are present is registered.
- **Multi-store ("configurable")**: if the `Configurable` section is present, store credentials are read from the `ozon_tokens` and `wb_tokens` tables and stock data is collected for every store in one run. Ozon rows also record the store group; `wb_stocks` in the configuration database has no `store_group` column, so Wildberries rows carry only the store. This mode collects stocks only and ignores `--groups`.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) 10.0.302 or later (pinned in `global.json`)
- PostgreSQL 14+, or Docker to run it with `compose.yaml`
- API keys for the marketplaces you want to collect (Ozon Seller API, Wildberries statistics / analytics / advert APIs, MPStats)

### 1. Configure

```bash
cp config.example.json config.json
```

`config.json` is git-ignored. Single-store mode uses these keys. Leave out the `OzonSettings` or `WbSettings` section to skip that marketplace; the analytics, advert and MPStats tokens are optional and enable their own command groups:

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

The settings are validated on start: a present section with a missing required key stops the run with exit code 2 and a list of what is missing, before any API call. Environment variables override the file, using `__` between section and key (for example `WbSettings__AuthKey`).

### 2. Create the database schema

To run PostgreSQL locally in Docker (user and password `marketplace`, databases `marketplace` and `configuration`):

```bash
docker compose up -d db
```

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
dotnet run -c Release -- --config config.json
```

Run only some command groups with `--groups`, separated by commas (or semicolons):

```bash
dotnet run -c Release -- --config config.json --groups OzonStock,WbStock
```

`--config` defaults to `config.json`; a relative path is looked up in the current folder, then next to the program. An unknown or not configured group, or a `--groups` value with no group names, stops the run with exit code 2 and the list of available groups. `--help` shows all options.

The old positional form `MarketplaceAnalytics config.json "OzonStock;WbStock"` still works and logs a deprecation warning with the equivalent named options. As before, its relative config path is looked up next to the program first.

The app runs once and exits, so in production it is started by a scheduler (cron or a CI/CD agent). Every build writes to PostgreSQL.

Exit codes, for the scheduler:

| Code | Meaning |
|---|---|
| 0 | Every command succeeded |
| 1 | At least one command failed (or, in multi-store mode, at least one store) |
| 2 | Invalid command line or configuration; nothing ran |
| 130 | Cancelled with Ctrl+C or SIGTERM |

On Ctrl+C or SIGTERM the commands get 5 seconds to stop: an API request in flight, its retries and the wait for an Ozon report stop at once, other work at the next page or database call; after that the process exits anyway. This is shorter than the 10 seconds `docker stop` waits before it kills the container, so a stopped container still exits with 130. Data already saved stays; a command interrupted before `SaveChanges` writes nothing.

Logs go to the console and to `logs/log_<start time>_<process id>.txt` next to the binary, one file per run (the start time is local, on a 24-hour clock). Both include the exception of a failed command.

### Run in Docker

```bash
docker compose run --rm app --groups OzonStock
```

The `app` service mounts `./config.json` at `/app/config.json`, where the default `--config` finds it. Inside compose the database host is `db`, so the connection strings in that file need `Host=db` instead of `Host=localhost`. The configuration is never copied into the image.

### Tests

```bash
dotnet test
```

The tests need no database or network. CI runs them on every pull request, together with a Docker image build.

## Project structure

```
ApiClients/               HTTP clients for Ozon, Wildberries and MPStats
Ozon/                     Ozon commands, models and OzonContext
WB/                       Wildberries commands, models and WbContext
Configurable/             Multi-store mode: token tables and ConfigurableContext
Migrations/               EF Core migrations, one folder per context
tests/                    xUnit tests for the command line, service registration and group selection
Program.cs                Entry point: command line, host, options validation
ServiceRegistration.cs    Registers commands, API clients and databases for the configured sections
CommandsExecutor.cs       Runs the selected command groups
```

## Known limitations and roadmap

This is the original production code, being improved step by step:

- [x] Upgrade to .NET 10 LTS, warning-free build with nullable reference types enforced
- [x] Generic Host, typed options (`IOptions<T>`) validated on start, named command-line options
- [x] One database for every build (no in-memory database in Debug), Dockerfile and Docker Compose setup
- [x] Exit codes for the scheduler, failures isolated per command group, cancellation on Ctrl+C and SIGTERM
- [x] HTTP resilience with `Microsoft.Extensions.Http.Resilience` (backoff, rate limits) instead of the hand-written retry loop
- [x] Exceptions instead of `null` for failed API calls, and structured logging
- [ ] Idempotent loads (upserts) and removal of the per-row lookups in some commands
- [x] GitHub Actions CI: build, unit tests and the Docker image on every pull request
- [ ] Integration tests against PostgreSQL and faked marketplace APIs
- [ ] Fix the report period once per run: the Wildberries report and Ozon deliveries compute it from the clock on every page, so a run that crosses midnight UTC switches period halfway

Current limitations: the weekly Wildberries report runs only on Tuesdays (hardcoded), and some commands append rows rather than upserting them. Every paged read has a limit and fails past it instead of saving a partial list: 100 pages of 1,000 rows for Ozon stocks, deliveries and analytics, 100 pages for the Wildberries report, 200 pages for `WbNmReport`, and for `OzonOrder` 10,000 supply orders and 10,000 items per order (100 pages of 100), which also fails when Ozon returns an empty page or no total count. The postings report is mapped to columns by position: the header is checked for its number of columns, not their names.

## License

[MIT](LICENSE)
