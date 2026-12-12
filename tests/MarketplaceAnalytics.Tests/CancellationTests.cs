using System.Net;
using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Ozon.Stocks;
using MarketplaceAnalytics.WB.Campaigns;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MarketplaceAnalytics.Tests;

public sealed class CancellationTests
{
    private static readonly TimeSpan Promptly = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task Cancelling_stops_a_hanging_request_without_retrying_it()
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        HangingHandler handler = new(onRequest: _ => cancellation.Cancel());
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(ApiResilienceSettings.Default);
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => handler));
        services.AddMarketplaceAnalytics(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OzonSettings:ClientId"] = "client",
            ["OzonSettings:ApiKey"] = "key",
            ["OzonSettings:ConnectionString"] = "Host=localhost",
        }).Build());
        using ServiceProvider provider = services.BuildServiceProvider();
        OzonApiClient client = provider.GetRequiredService<OzonApiClient>();

        Task call = client.GetStocks<StockItemModel>(0, cancellation.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call.WaitAsync(Promptly, TestContext.Current.CancellationToken));
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task Cancelling_stops_waiting_for_an_ozon_report_between_checks()
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        StubHttpMessageHandler handler = new("""{"result":{"error":"","file":""}}""");
        OzonApiClient client = new(handler.CreateClient("https://api-seller.ozon.ru/"));

        Task wait = client.WaitForReportFile("R-1", new CancelOnPauseTimeProvider(cancellation), cancellation.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait.WaitAsync(Promptly, TestContext.Current.CancellationToken));
        Assert.Single(handler.RequestBodies);
    }

    [Fact]
    public async Task A_cancelled_campaign_read_stops_the_command_instead_of_counting_as_a_failed_campaign()
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        // One campaign, so no later loop pass can throw the cancellation on its own: only the catch filter decides.
        HangingHandler handler = new(
            answer: request => request.RequestUri!.AbsolutePath == "/adv/v1/adverts"
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""[{"advertId":1}]""") }
                : null,
            onRequest: request =>
            {
                if (request.RequestUri!.AbsolutePath == "/adv/v1/advert")
                {
                    cancellation.Cancel();
                }
            });
        WbAdvertApiClient client = new(new HttpClient(handler) { BaseAddress = new Uri("https://advert-api.wildberries.ru/") });

        Task read = CampaignCommand.ReadCampaigns(client, DateTime.UtcNow, cancellation.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read.WaitAsync(Promptly, TestContext.Current.CancellationToken));
    }

    // Answers what `answer` returns; hangs until cancelled when it returns null.
    private sealed class HangingHandler(Func<HttpRequestMessage, HttpResponseMessage?>? answer = null, Action<HttpRequestMessage>? onRequest = null) : HttpMessageHandler
    {
        private int _requests;

        public int Requests => _requests;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requests);
            onRequest?.Invoke(request);
            if (answer?.Invoke(request) is { } response)
            {
                return response;
            }

            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("Unreachable");
        }
    }

    // Cancels the run when the code starts a pause; the pause itself never ends on its own.
    private sealed class CancelOnPauseTimeProvider(CancellationTokenSource cancellation) : TimeProvider
    {
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            cancellation.Cancel();
            return new NeverFiringTimer();
        }

        private sealed class NeverFiringTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;

            public void Dispose()
            {
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
