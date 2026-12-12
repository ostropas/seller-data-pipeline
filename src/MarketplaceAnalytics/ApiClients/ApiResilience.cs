using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;

namespace MarketplaceAnalytics.ApiClients;

internal sealed record ApiResilienceSettings(int MaxRetryAttempts, TimeSpan BaseDelay, TimeSpan AttemptTimeout, TimeSpan TotalTimeout)
{
    // WB statistics endpoints allow about one request a minute, so the backoff spans several minutes.
    public static ApiResilienceSettings Default { get; } =
        new(MaxRetryAttempts: 5, BaseDelay: TimeSpan.FromSeconds(10), AttemptTimeout: TimeSpan.FromMinutes(2), TotalTimeout: TimeSpan.FromMinutes(15));
}

internal static class ApiResilience
{
    public static IHttpClientBuilder AddApiResilience(this IHttpClientBuilder builder)
    {
        // The pipeline's timeouts end when the headers arrive; HttpClient.Timeout is what still bounds reading the body.
        // It spans the whole call, so it is set past the pipeline's total budget instead of cutting across retries.
        builder.ConfigureHttpClient((provider, client) =>
        {
            ApiResilienceSettings settings = provider.GetRequiredService<ApiResilienceSettings>();
            client.Timeout = settings.TotalTimeout + settings.AttemptTimeout;
        });
        builder.AddResilienceHandler("marketplace-api", (pipeline, context) =>
        {
            ApiResilienceSettings settings = context.ServiceProvider.GetRequiredService<ApiResilienceSettings>();
            ILogger logger = context.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ApiResilience));

            pipeline.AddTimeout(settings.TotalTimeout);
            pipeline.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = settings.MaxRetryAttempts,
                Delay = settings.BaseDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldRetryAfterHeader = true,
                OnRetry = args =>
                {
                    logger.LogWarning(
                        "Retrying {Endpoint} after {Outcome} in {Delay} (retry {Retry} of {MaxRetries})",
                        args.Context.GetRequestMessage()?.RequestUri?.AbsolutePath ?? "request",
                        args.Outcome.Result is { } response ? (int)response.StatusCode : args.Outcome.Exception?.GetType().Name,
                        args.RetryDelay, args.AttemptNumber + 1, settings.MaxRetryAttempts);
                    return default;
                },
            });
            pipeline.AddTimeout(settings.AttemptTimeout);
        });
        return builder;
    }
}
