# Seller Data Pipeline

[![CI](https://github.com/ostropas/seller-data-pipeline/actions/workflows/ci.yml/badge.svg)](https://github.com/ostropas/seller-data-pipeline/actions/workflows/ci.yml)

A .NET data pipeline that collects seller data from the **Ozon** and **Wildberries** marketplace APIs (plus **MPStats** price data) and stores it in **PostgreSQL** for analytics and reporting.

It was built and run in production in 2023–2024 to give marketplace sellers one place to analyse orders, sales, stocks, deliveries, financial reports and advertising campaigns across both marketplaces. The repository was republished in 2026 with a cleaned history (credentials and client data removed).

## What it collects

Every table a command writes has a natural key with a unique index, so re-running a command for the same period updates rows instead of adding them again; child tables (`ozon_daily_*`, `wb_campaigns_*`, `wb_nm_*`, …) belong to their parent row. The key is in the last column; *daily snapshot* means the key also includes `snapshot_date`, the UTC day of the run, and the next day adds new rows. For stocks a second run on the same day replaces that store's whole day, so a row the later run no longer returns is deleted (an empty response changes nothing, so an API that briefly returns no rows does not wipe the day); for the other snapshots it replaces the rows it returns again, and rows it does not return keep their earlier values.

| Source | Command group | Data | Tables (natural key) |
|---|---|---|---|
| Ozon | `OzonStock` | Stock levels per warehouse | `ozon_stocks` (store, sku, warehouse; daily snapshot) |
| Ozon | `OzonDelivery` | FBO postings for the last 60 days, with analytics and financial data; postings already stored get their status, commission and payout updated | `ozon_delivery_items` (store, posting number), with `ozon_products`, `ozon_delivery_*`, `ozon_financial_product` |
| Ozon | `OzonDailyDelivery` | FBO postings for the last day, with products, analytics and financial data | `ozon_daily_delivery_items` (store, posting number; daily snapshot), with `ozon_daily_*` |
| Ozon | `OzonAnalytics` | Daily product analytics metrics | `ozon_analytics` (store, sku, day) |
| Ozon | `OzonOrder` | Supply orders and their items; orders already stored get their state updated | `ozon_supply_orders` (store, supply order), with `ozon_order_supply_*` |
| Ozon | `OzonPosting` | Postings report (CSV export from the Ozon reports API) for the last 3 months (UTC); an empty report, a row with the wrong number of columns or a value that does not parse fails the command | `ozon_posting_main` (store, posting, Ozon product id) |
| Wildberries | `WbStock` | Stock levels | `wb_stocks` (store, barcode, warehouse; daily snapshot) |
| Wildberries | `WbOrder` | Orders for the last 60 days | `wb_orders` (store, `srid`) |
| Wildberries | `WbSale` | Sales and returns for the last 60 days (a sale and its return share an `srid`) | `wb_sales` (store, `saleID`) |
| Wildberries | `WbReport` | Detailed weekly sales report (realization report) | `wb_reports` (store, `rrd_id`) |
| Wildberries | `WbCampaign` | Advertising campaigns with daily statistics | `wb_campaigns` (store, campaign; daily snapshot), with `wb_campaigns_*` |
| Wildberries | `WbNmReport` | Product card statistics (views, cart, orders, conversions) | `wb_nm_cards` (store, `nmID`; daily snapshot), with `wb_nm_*` |
| MPStats | `WbPrices` | Price data for the sellers listed in `WbSettings:MpStatSellers` | `wb_mp_stat_prices` (store, seller, product; daily snapshot) |

Flat tables are written with `INSERT … ON CONFLICT DO UPDATE` on their key through [FlexLabs.EntityFrameworkCore.Upsert](https://github.com/artiomchi/FlexLabs.Upsert), wrapped in `DbContextUpsert.UpsertAsync`, which runs all batches in one transaction. A key that appears twice in one API response keeps its last row, and the run logs a warning with the number of rows dropped. Stocks are replaced per store and day (`DbContextUpsert.ReplaceDayAsync`). Rows with child tables (campaigns, product cards, daily deliveries) are replaced instead (`DbContextUpsert.ReplaceAsync`): in one transaction the stored rows with the same keys are deleted, their child rows with them, and the new ones inserted, so their `id` values change on every run and nothing outside should reference them. Wildberries orders without an `srid` (an empty one is stored as `NULL`) are outside the key: they are inserted again on every run, and the run logs a warning with their number. `OzonDelivery` postings and `OzonOrder` supply orders stored before `store_id` existed are matched as well and get the store, unless the store already has its own row for that posting or order; then the old row is left as it is.

Money that arrives with kopecks (prices, sums, payouts, commissions, fees, penalties, advertising spend) is `decimal` in code and `numeric` in the database, read from JSON and CSV without passing through `float`. Amounts the APIs send in whole roubles stay `integer` (Wildberries stock `Price`, campaign `sum_price` and `dailyBudget`, product card `*SumRub` and `avgPriceRub`, several MPStats prices), and Ozon's `client_price`, product `price` and posting `delivery_price` stay the text the APIs send. Rates, percentages, counts, ratings and weights stay floating point.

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
- **One period per run**: the start time of the run is read from `TimeProvider` once (`RunStart`), and every period is counted from it: "the last day", "the last 60 days", the week of the Wildberries report and its Tuesday check. A run that crosses midnight UTC therefore asks for the same period on every page, in every command and, in multi-store mode, for every store. `update_time` and `snapshot_date` are still stamped when a command's rows arrive, so in such a run they can fall on the next day.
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
- **Multi-store ("configurable")**: if the `Configurable` section is present, store credentials are read from the `ozon_tokens` and `wb_tokens` tables and stock data is collected for every store in one run. Ozon rows also record the store group; `wb_stocks` in the configuration database has no `store_group` column, so Wildberries rows carry only the store. This mode collects stocks only and ignores `--groups`. The token name is the `store_id` of every row, so stores whose tokens share a name are skipped, logged and counted as failed; a store that fails does not affect the others.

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
dotnet ef database update --project src/MarketplaceAnalytics --context OzonContext
dotnet ef database update --project src/MarketplaceAnalytics --context WbContext
```

For multi-store mode, run the same command with `--context ConfigurableContext` against the configuration database.

**Upgrading an existing database:** back it up before applying the `AddNaturalKeys` migrations, and apply them outside the scheduler's window. Earlier versions appended the same rows on every run, and the unique keys cannot be built over those copies, so each migration first deletes them in the same transaction: for every key it keeps the row with the highest `id` (the latest load) and deletes the others, child rows included (the Wildberries migration first makes `wb_nm_conversions` cascade with its cards). It also adds `snapshot_date` to the snapshot tables and fills it with the UTC day of `update_time`; product cards loaded before `update_time` existed (it holds `0001-01-01` there) take the end of their report period instead, and those without a readable period get a day of their own before 2000 (`1999-12-31` minus the number of the copy of that card), so none of them is merged with another. It turns empty `wb_orders.srid` values into `NULL`. The migration holds exclusive locks on these tables until it commits and rewrites the snapshot tables, so on a large database it takes a while. Old `update_time` values were written as local time of the database session, so check `SHOW TimeZone` first: on a server that is not on UTC, rows loaded near midnight can be dated to the neighbouring day.

### 3. Run

```bash
dotnet run --project src/MarketplaceAnalytics -c Release -- --config config.json
```

Run only some command groups with `--groups`, separated by commas (or semicolons):

```bash
dotnet run --project src/MarketplaceAnalytics -c Release -- --config config.json --groups OzonStock,WbStock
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

The tests need no network. The ones that check writes, migrations and re-runs need PostgreSQL: point `MARKETPLACE_TEST_DB` at a server whose user can create databases, and each test creates and drops its own database. Without the variable they are skipped, except in CI (`CI=true`), where they fail: CI runs them against a PostgreSQL 17 service container.

```bash
docker compose up -d db
MARKETPLACE_TEST_DB="Host=localhost;Username=marketplace;Password=marketplace" dotnet test
```

CI runs all the tests on every pull request, the PostgreSQL ones against a service container, together with a Docker image build.

## Project structure

```
src/MarketplaceAnalytics/     The application
  ApiClients/                 HTTP clients for Ozon, Wildberries and MPStats
  Ozon/                       Ozon commands, models and OzonContext
  WB/                         Wildberries commands, models and WbContext
  Configurable/               Multi-store mode: token tables and ConfigurableContext
  Migrations/                 EF Core migrations, one folder per context
  Program.cs                  Entry point: command line, host, options validation
  ServiceRegistration.cs      Registers commands, API clients and databases for the configured sections
  DbContextUpsert.cs          Idempotent writes: upsert on a natural key, replace rows that have child rows
  CommandsExecutor.cs         Runs the selected command groups
tests/MarketplaceAnalytics.Tests/   xUnit tests: command line, options, API clients, paging, and (with PostgreSQL) writes, re-runs and migrations
Dockerfile, compose.yaml      The image of the app and a local PostgreSQL
```

## Known limitations and roadmap

This is the original production code, being improved step by step:

- [x] Upgrade to .NET 10 LTS, warning-free build with nullable reference types enforced
- [x] Generic Host, typed options (`IOptions<T>`) validated on start, named command-line options
- [x] One database for every build (no in-memory database in Debug), Dockerfile and Docker Compose setup
- [x] Exit codes for the scheduler, failures isolated per command group, cancellation on Ctrl+C and SIGTERM
- [x] HTTP resilience with `Microsoft.Extensions.Http.Resilience` (backoff, rate limits) instead of the hand-written retry loop
- [x] Exceptions instead of `null` for failed API calls, and structured logging
- [x] Idempotent loads (upserts on unique natural keys) and removal of the per-row lookups
- [x] GitHub Actions CI: build, tests and the Docker image on every pull request
- [x] Integration tests against PostgreSQL in CI
- [x] Money stored as `numeric` instead of `real` / `double precision`
- [x] One report period per run: the start time is read from the clock once, so a run that crosses midnight UTC no longer switches period halfway

Current limitations: the weekly Wildberries report runs only on Tuesdays (hardcoded; a run that started on Tuesday counts). The keys of `wb_stocks` (barcode and warehouse) and `wb_mp_stat_prices` (seller and product) are assumed unique within one response; if the API ever sends two rows for one key, the last one is kept. Every paged read has a limit and fails past it instead of saving a partial list: 100 pages of 1,000 rows for Ozon stocks, deliveries and analytics, 100 pages for the Wildberries report, 200 pages for `WbNmReport`, and for `OzonOrder` 10,000 supply orders and 10,000 items per order (100 pages of 100), which also fails when Ozon returns an empty page or no total count. The postings report is mapped to columns by position: the header is checked for its number of columns, not their names.

Two older choices are known and left as they are:

- **Legacy timestamp mode.** `Program.cs` turns on `Npgsql.EnableLegacyTimestampBehavior`. The time columns are `timestamp with time zone` and the code writes UTC, but in this mode Npgsql sends a `DateTime` without its zone and PostgreSQL reads it in the time zone of the session. Stored times are right only while that zone is UTC, which is the default of the PostgreSQL image in `compose.yaml`; on a server with another `TimeZone` they are shifted by its offset. Times read back come converted to the local zone of the machine that runs the app. Without the switch Npgsql accepts only `DateTime` values marked as UTC for these columns, so turning it off means checking every date the app writes, the ones parsed from API answers included, and the rows already stored.
- **Two JSON serializers.** Request bodies are written with `System.Text.Json`, answers are read with Newtonsoft.Json, and the "required" checks that make an answer without its wrapper fail are Newtonsoft attributes on the models. The two differ in how they match property names, read numbers sent as strings and parse dates, so moving the answers to `System.Text.Json` means re-checking every model against real API responses.

## License

[MIT](LICENSE)
