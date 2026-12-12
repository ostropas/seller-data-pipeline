using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.Ozon;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Tests;

public sealed class ApiResilienceTests
{
    private static readonly ApiResilienceSettings Fast =
        new(MaxRetryAttempts: 3, BaseDelay: TimeSpan.FromMilliseconds(1), AttemptTimeout: TimeSpan.FromMilliseconds(500), TotalTimeout: TimeSpan.FromSeconds(30));

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Retries_server_errors_timeouts_and_rate_limits_until_the_call_succeeds(HttpStatusCode failure)
    {
        SequenceHandler handler = new(Status(failure), Status(failure), Status(HttpStatusCode.OK));

        using HttpResponseMessage response = await CreateClient(handler).GetAsync("v1/ping", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Fails_at_once_on_client_errors(HttpStatusCode failure)
    {
        SequenceHandler handler = new(Status(failure), Status(HttpStatusCode.OK));

        using HttpResponseMessage response = await CreateClient(handler).GetAsync("v1/ping", TestContext.Current.CancellationToken);

        Assert.Equal(failure, response.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Gives_up_after_the_configured_number_of_retries()
    {
        SequenceHandler handler = new(Enumerable.Repeat(Status(HttpStatusCode.ServiceUnavailable), 10).ToArray());

        using HttpResponseMessage response = await CreateClient(handler).GetAsync("v1/ping", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(Fast.MaxRetryAttempts + 1, handler.Requests.Count);
    }

    [Fact]
    public async Task Waits_as_long_as_retry_after_asks()
    {
        HttpResponseMessage rateLimited = new(HttpStatusCode.TooManyRequests);
        rateLimited.Headers.RetryAfter = new(TimeSpan.FromSeconds(1));
        SequenceHandler handler = new(_ => Task.FromResult(rateLimited), Status(HttpStatusCode.OK));

        Stopwatch elapsed = Stopwatch.StartNew();
        using HttpResponseMessage response = await CreateClient(handler).GetAsync("v1/ping", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(elapsed.Elapsed >= TimeSpan.FromMilliseconds(900), $"Retried after {elapsed.Elapsed}");
    }

    [Fact]
    public async Task Retries_an_attempt_that_hangs_past_its_timeout()
    {
        SequenceHandler handler = new(
            async cancellationToken =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK);
            },
            Status(HttpStatusCode.OK));

        using HttpResponseMessage response = await CreateClient(handler).GetAsync("v1/ping", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Gives_up_on_a_response_body_that_stops_arriving()
    {
        ApiResilienceSettings settings = Fast with { AttemptTimeout = TimeSpan.FromMilliseconds(200), TotalTimeout = TimeSpan.FromMilliseconds(500) };
        SequenceHandler handler = new(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new StalledStream()) }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CreateClient(handler, settings)
            .GetAsync("v1/report", TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Sends_the_same_post_body_on_every_attempt()
    {
        SequenceHandler handler = new(Status(HttpStatusCode.BadGateway), Status(HttpStatusCode.OK));
        using JsonContent content = JsonContent.Create(new { limit = 1000, offset = 0 });

        using HttpResponseMessage response = await CreateClient(handler).PostAsync("v2/analytics/stock_on_warehouses", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["""{"limit":1000,"offset":0}""", """{"limit":1000,"offset":0}"""], handler.Requests.Select(request => request.Body));
    }

    [Fact]
    public async Task Multi_store_ozon_clients_send_the_store_token_and_retry()
    {
        SequenceHandler handler = new(Status(HttpStatusCode.ServiceUnavailable), Json("""{"result":{"rows":[]}}"""));
        using ServiceProvider provider = CreateProvider(handler, new() { ["Configurable:ConnectionString"] = "Host=localhost" });

        OzonApiClient client = provider.GetRequiredService<OzonApiClient.OzonApiClientFactory>()
            .Create(new OzonTokensModel { ClientId = "store-client", ApiKey = "store-key", Name = "Store" });
        await client.GetStocks<StockItemModelForTests>(0, TestContext.Current.CancellationToken);

        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, request =>
        {
            Assert.Equal("https://api-seller.ozon.ru/v2/analytics/stock_on_warehouses", request.Uri);
            Assert.Equal("store-client", request.Headers["Client-Id"]);
            Assert.Equal("store-key", request.Headers["Api-Key"]);
        });
    }

    [Fact]
    public async Task Multi_store_wildberries_clients_send_the_store_token_and_retry()
    {
        SequenceHandler handler = new(Status(HttpStatusCode.TooManyRequests), Json("[]"));
        using ServiceProvider provider = CreateProvider(handler, new() { ["Configurable:ConnectionString"] = "Host=localhost" });

        WbApiClient client = provider.GetRequiredService<WbApiClient.WbApiClientFactory>()
            .Create(new WbTokensModel { AuthKey = "store-token", Name = "Store" });
        await client.GetStocks(DateTime.UtcNow, 1, TestContext.Current.CancellationToken);

        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, request =>
        {
            Assert.StartsWith("https://statistics-api.wildberries.ru/api/v1/supplier/stocks", request.Uri);
            Assert.Equal("store-token", request.Headers["Authorization"]);
        });
    }

    [Fact]
    public async Task Report_files_are_downloaded_without_ozon_credentials_and_with_retries()
    {
        SequenceHandler handler = new(Status(HttpStatusCode.BadGateway), Json("a;b"));
        using ServiceProvider provider = CreateProvider(handler, OzonSection);

        string file = await provider.GetRequiredService<OzonReportFileClient>()
            .Download(new Uri("https://cdn.ozon.example/report.csv?signature=secret"), TestContext.Current.CancellationToken);

        Assert.Equal("a;b", file);
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, request =>
        {
            Assert.False(request.Headers.ContainsKey("Client-Id"));
            Assert.False(request.Headers.ContainsKey("Api-Key"));
        });
    }

    [Fact]
    public async Task A_failed_report_download_names_the_host_but_not_the_signed_link()
    {
        SequenceHandler handler = new(Status(HttpStatusCode.Forbidden));
        using ServiceProvider provider = CreateProvider(handler, OzonSection);

        HttpRequestException error = await Assert.ThrowsAsync<HttpRequestException>(() => provider.GetRequiredService<OzonReportFileClient>()
            .Download(new Uri("https://cdn.ozon.example/report.csv?signature=secret"), TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
        Assert.Contains("cdn.ozon.example", error.Message);
        Assert.DoesNotContain("secret", error.Message);
    }

    [Fact]
    public async Task Logs_never_contain_the_signed_link_of_a_report_file()
    {
        SequenceHandler handler = new(Status(HttpStatusCode.ServiceUnavailable), Json("a;b"));
        CapturingLoggerProvider logs = new();
        using ServiceProvider provider = CreateProvider(handler, OzonSection, logs);

        await provider.GetRequiredService<OzonReportFileClient>()
            .Download(new Uri("https://cdn.ozon.example/report.csv?signature=secret"), TestContext.Current.CancellationToken);

        Assert.Contains(logs.Messages, message => message.Contains("cdn.ozon.example"));
        Assert.Contains(logs.Messages, message => message.StartsWith("Retrying /report.csv"));
        Assert.DoesNotContain(logs.Messages, message => message.Contains("secret"));
    }

    private static readonly Dictionary<string, string?> OzonSection = new()
    {
        ["OzonSettings:ClientId"] = "client",
        ["OzonSettings:ApiKey"] = "key",
        ["OzonSettings:ConnectionString"] = "Host=localhost",
    };

    private static HttpClient CreateClient(SequenceHandler handler, ApiResilienceSettings? settings = null)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(settings ?? Fast);
        services.AddHttpClient("test", client => client.BaseAddress = new Uri("https://marketplace.example/"))
            .AddApiResilience()
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>().CreateClient("test");
    }

    private static ServiceProvider CreateProvider(SequenceHandler handler, Dictionary<string, string?> settings, ILoggerProvider? logs = null)
    {
        ServiceCollection services = new();
        services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Trace);
            if (logs is not null)
            {
                logging.AddProvider(logs);
            }
        });
        services.AddSingleton(Fast);
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => handler));
        services.AddMarketplaceAnalytics(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        return services.BuildServiceProvider();
    }

    private static Func<CancellationToken, Task<HttpResponseMessage>> Status(HttpStatusCode status) =>
        _ => Task.FromResult(new HttpResponseMessage(status));

    private static Func<CancellationToken, Task<HttpResponseMessage>> Json(string body) =>
        _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

    private sealed class StockItemModelForTests : Ozon.Stocks.StockItemModel;

    private sealed class StalledStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
    {
        public System.Collections.Concurrent.ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Enqueue(formatter(state, exception));

        public void Dispose()
        {
        }
    }

    private sealed record RecordedRequest(string Uri, Dictionary<string, string> Headers, string Body);

    private sealed class SequenceHandler(params Func<CancellationToken, Task<HttpResponseMessage>>[] responses) : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new RecordedRequest(
                request.RequestUri!.ToString(),
                request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value)),
                body));
            return await responses[Requests.Count - 1](cancellationToken);
        }
    }
}
