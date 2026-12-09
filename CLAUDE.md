# Seller Data Pipeline

.NET 10 console app that collects seller data from the Ozon, Wildberries and MPStats APIs and stores it in PostgreSQL for analytics. It runs once per start from a scheduler. A portfolio project built from code that ran in production: the goal is reliable integration with third-party APIs (idempotent loads, rate limits, recovery after a failure), not more datasets.

[README.md](README.md) is the reference for run modes, configuration, command groups and the roadmap. Read the relevant section before changing behaviour, and update it in the same change.

## Commands

- Build: `dotnet build` (solution `MarketplaceAnalytics.sln`; warnings are errors).
- Test: `dotnet test` (xUnit v3 on Microsoft.Testing.Platform, set in `global.json`). Add or update a test with every behaviour change. Test names read as sentences: `Rejects_unknown_groups_before_running_anything`.
- Local database: `docker compose up -d db` (PostgreSQL 17 on `localhost:5432`, user and password `marketplace`, databases `marketplace` and `configuration`).
- Schema: `MARKETPLACE_DB_CONNECTION="Host=localhost;Database=marketplace;Username=marketplace;Password=marketplace" dotnet ef database update --context OzonContext` (likewise `WbContext`; `ConfigurableContext` against the `configuration` database).
- Run: `dotnet run -- --config config.json --groups OzonStock,WbStock`. `--help` lists the options. In Docker: `docker compose run --rm app --groups OzonStock`.

Configuration comes from the file given with `--config` and environment variables (`WbSettings__AuthKey`, …). Every options class is validated before any command runs; a bad value stops the run with exit code 2. `config.json` is git-ignored and holds real tokens.

## Layout

| Path | What it is |
|---|---|
| `Program.cs` | Entry point: command line, host, options validation |
| `ServiceRegistration.cs` | Registers commands, API clients and `DbContext`s for the sections present in the configuration |
| `CommandsExecutor.cs` | Runs the selected command groups: groups in parallel, commands inside a group in order; isolates failures and logs the summary |
| `ConfigurableExecutor.cs` | Multi-store mode: stocks for every store from the token tables |
| `ApiClients/` | Typed `HttpClient` wrappers for Ozon, Wildberries and MPStats |
| `Ozon/`, `WB/` | One folder per dataset: command, models; `OzonContext`, `WbContext` |
| `Configurable/` | Multi-store mode: token tables and `ConfigurableContext` |
| `Migrations/` | EF Core migrations, one folder per context |
| `tests/MarketplaceAnalytics.Tests` | xUnit tests; excluded from the main project, which globs every `.cs` file below the root |
| `.github/` | `ci.yml` (build, tests, Docker image) and `ai-review.yml` (Gemini review comment) |
| `azure-pipelines.yml` | Legacy deploy: copies the build over SSH |

## Invariants

Older code breaks some of these; the README roadmap tracks the fixes. Don't copy an old pattern into new code.

- **A failed API call never looks like empty data.** A non-success status or an unparseable body is an exception with the URL and status, not `default`, `null` or an empty list.
- **A failed command never looks like success.** The run ends with a non-zero exit code when any command failed.
- **Re-running a command for the same period does not duplicate rows.** Each table has a natural key with a unique index, and writes upsert on it (`INSERT … ON CONFLICT DO UPDATE`). No "delete everything, insert again" outside one transaction.
- **Retries live in one place: the HTTP client pipeline.** Only 429, 408 and 5xx are retried, with backoff and `Retry-After`; 400, 401 and 403 fail at once. Commands don't add their own retry loops. Polling a report until it is ready is not a retry and stays bounded.
- **Pagination is bounded and loud.** Hitting the page limit is an error, not a silent stop.
- **Never log secrets or payloads.** No tokens, API keys, connection strings, request or response bodies in logs or exception messages. Log the endpoint, status, store and row counts.
- **Existing configuration files keep working.** Keys in `config.json` and the command-line options are a contract with the production scheduler.
- **Money is `decimal`, stored times are UTC.** Code that decides by time takes it from `TimeProvider`.

## Conventions

Follow these unless the task is to change them:

- Options classes with DataAnnotations, bound to their section and `ValidateOnStart()`; enabling a feature depends on its section or token being present. No reading configuration by string keys.
- HTTP clients are typed clients from `IHttpClientFactory`; never `new HttpClient()`. Resilience through `Microsoft.Extensions.Http.Resilience`.
- `System.Text.Json` for new serialization code.
- Logging through `ILogger` with message templates and named placeholders, never string interpolation; pass the exception object, not `e.Message`.
- Async APIs take a `CancellationToken` and pass it on, down to EF Core calls.
- EF Core with Npgsql and `UseSnakeCaseNamingConvention()`. Schema changes only through new migrations in the folder of their context. Load existing keys with one query, not a query per row; reads use `AsNoTracking`.
- Parallelism is bounded (`Parallel.ForEachAsync` with a limit), not `Task.Run` with a delay.
- Tests: xUnit; PostgreSQL in Testcontainers, the marketplaces faked with WireMock.Net or a fake `HttpMessageHandler`. No in-memory database.
- Types are `internal sealed` unless something outside the assembly needs them.
- Comments: as few as possible. Write one only where the code cannot show why: a non-obvious constraint, a workaround, or a deliberate choice someone would otherwise "fix". Don't restate what the code does, don't add XML doc comments to internal types or self-explanatory members, and don't add section banners. Names and tests carry the explanation; behaviour and trade-offs go in the README.
- Code, comments, README and commit messages are in English.

## Ask before changing

- Table and column names: reports and dashboards read them.
- Configuration keys and command-line options.
- A migration that is already committed. Add a new migration instead.
- NuGet packages and their versions.
- `Dockerfile`, `compose.yaml`, `.github/` and `azure-pipelines.yml`.
- Creating a GitHub repository, pushing, or changing its visibility.

Never commit `config.json`, real tokens or connection strings with real passwords. The compose database password is a local development value.

## Git

- `main` is the default branch. Each piece of work gets its own branch and lands through a pull request.
- After an implementation, refactor or multi-file fix, run the `code-review` agent (`.claude/agents/code-review.md`) before committing; `/code-review` runs the same review. For changes to API error handling, retries, writes to the database or anything that touches tokens, run it once more with `model: sonnet` and list first the findings both runs raised. Review output is a proposal: show it to the user and apply nothing unasked.
- Commit in small, meaningful steps. Subjects are one imperative sentence without a prefix, for example "Read MPStats seller names from configuration".

## CI/CD

- `ai-review.yml`, on pull requests: one AI review comment, updated per push; non-blocking unless `AI_REVIEW_BLOCKING` is set. Needs the `GEMINI_API_KEY` secret.
- `ci.yml`, on pull requests and pushes to `main`: restore, build and test in Release; build the Docker image and start it with `--help`; check `compose.yaml`.
- `azure-pipelines.yml` builds and copies `bin/Release/net10.0` to the server over SSH. It triggers on `master`, while the default branch is `main`.
