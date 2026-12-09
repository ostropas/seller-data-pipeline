using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MarketplaceAnalytics.Tests;

public sealed class ExitCodeTests
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromMilliseconds(200);

    [Fact]
    public async Task Exits_with_0_when_every_command_succeeds()
    {
        int exitCode = await Run((_, _) => Task.FromResult(RunResult.Succeeded));

        Assert.Equal(Program.ExitSucceeded, exitCode);
    }

    [Fact]
    public async Task Exits_with_1_when_a_command_fails()
    {
        int exitCode = await Run((_, _) => Task.FromResult(RunResult.CommandsFailed));

        Assert.Equal(Program.ExitFailed, exitCode);
    }

    [Fact]
    public async Task Exits_with_1_when_the_executor_throws()
    {
        int exitCode = await Run((_, _) => throw new InvalidOperationException("Database is down"));

        Assert.Equal(Program.ExitFailed, exitCode);
    }

    [Fact]
    public async Task Exits_with_2_for_unknown_groups()
    {
        int exitCode = await Run((_, _) => throw new UsageException("Unknown or not configured command groups: Nope."));

        Assert.Equal(Program.ExitUsageError, exitCode);
    }

    [Fact]
    public async Task Exits_with_130_when_stopped()
    {
        int exitCode = await Run(async (lifetime, cancellationToken) =>
        {
            lifetime.StopApplication();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return RunResult.Succeeded;
        });

        Assert.Equal(Program.ExitCancelled, exitCode);
    }

    [Fact]
    public async Task Exits_with_130_after_the_grace_period_when_a_command_ignores_cancellation()
    {
        Task<int> run = Run(async (lifetime, _) =>
        {
            lifetime.StopApplication();
            await Task.Delay(Timeout.Infinite, CancellationToken.None);
            return RunResult.Succeeded;
        });

        Task finished = await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

        Assert.Same(run, finished);
        Assert.Equal(Program.ExitCancelled, await run);
    }

    private static async Task<int> Run(Func<IHostApplicationLifetime, CancellationToken, Task<RunResult>> execute)
    {
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Services.AddLogging();
        builder.Services.Configure<ConsoleLifetimeOptions>(options => options.SuppressStatusMessages = true);
        builder.Services.AddSingleton<ICommandsExecutor>(services =>
            new FakeExecutor(services.GetRequiredService<IHostApplicationLifetime>(), execute));

        using IHost host = builder.Build();
        return await Program.RunAsync(host, [], GracePeriod);
    }

    private sealed class FakeExecutor(
        IHostApplicationLifetime lifetime,
        Func<IHostApplicationLifetime, CancellationToken, Task<RunResult>> execute) : ICommandsExecutor
    {
        public Task<RunResult> ExecuteCommands(IReadOnlyCollection<string> groups, CancellationToken cancellationToken) =>
            execute(lifetime, cancellationToken);
    }
}
