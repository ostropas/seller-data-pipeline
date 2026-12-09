using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

public sealed class CommandsExecutorTests
{
    private readonly ConcurrentQueue<string> _executed = new();

    [Fact]
    public async Task Runs_every_command_when_no_groups_are_given()
    {
        CommandsExecutor executor = CreateExecutor(Command("OzonStock", "ozon-stock"), Command("WbStock", "wb-stock"), Command("WbSale", "wb-sale"));

        RunResult result = await executor.ExecuteCommands([], TestContext.Current.CancellationToken);

        Assert.Equal(RunResult.Succeeded, result);
        Assert.Equal(["ozon-stock", "wb-sale", "wb-stock"], _executed.Order());
    }

    [Fact]
    public async Task Runs_only_the_requested_groups()
    {
        CommandsExecutor executor = CreateExecutor(Command("OzonStock", "ozon-stock"), Command("WbStock", "wb-stock"), Command("WbSale", "wb-sale"));

        await executor.ExecuteCommands(["WbStock", "OzonStock"], TestContext.Current.CancellationToken);

        Assert.Equal(["ozon-stock", "wb-stock"], _executed.Order());
    }

    [Fact]
    public async Task Runs_the_commands_of_a_group_in_registration_order()
    {
        CommandsExecutor executor = CreateExecutor(Command("OzonDelivery", "first"), Command("OzonDelivery", "second"), Command("OzonDelivery", "third"));

        await executor.ExecuteCommands(["OzonDelivery"], TestContext.Current.CancellationToken);

        Assert.Equal(["first", "second", "third"], _executed);
    }

    [Fact]
    public async Task Rejects_unknown_groups_before_running_anything()
    {
        CommandsExecutor executor = CreateExecutor(Command("OzonStock", "ozon-stock"), Command("WbStock", "wb-stock"));

        UsageException error = await Assert.ThrowsAsync<UsageException>(
            () => executor.ExecuteCommands(["WbStock", "WbCampaign"], TestContext.Current.CancellationToken));

        Assert.Contains("WbCampaign", error.Message);
        Assert.Contains("Available: OzonStock, WbStock", error.Message);
        Assert.Empty(_executed);
    }

    [Fact]
    public async Task A_failed_command_fails_the_run_while_other_groups_finish()
    {
        CommandsExecutor executor = CreateExecutor(
            Command("OzonStock", "ozon-stock", failure: new InvalidOperationException("Ozon is down")),
            Command("WbStock", "wb-stock"),
            Command("WbSale", "wb-sale"));

        RunResult result = await executor.ExecuteCommands([], TestContext.Current.CancellationToken);

        Assert.Equal(RunResult.CommandsFailed, result);
        Assert.Equal(["ozon-stock", "wb-sale", "wb-stock"], _executed.Order());
    }

    [Fact]
    public async Task A_failed_command_skips_the_rest_of_its_group()
    {
        CommandsExecutor executor = CreateExecutor(
            Command("OzonDelivery", "first"),
            Command("OzonDelivery", "second", failure: new InvalidOperationException("Ozon is down")),
            Command("OzonDelivery", "third"),
            Command("WbStock", "wb-stock"));

        RunResult result = await executor.ExecuteCommands([], TestContext.Current.CancellationToken);

        Assert.Equal(RunResult.CommandsFailed, result);
        Assert.Equal(["first", "second", "wb-stock"], _executed.Order());
    }

    [Fact]
    public async Task A_timeout_inside_a_command_counts_as_a_failure_not_a_cancellation()
    {
        CommandsExecutor executor = CreateExecutor(
            Command("OzonStock", "ozon-stock", failure: new TaskCanceledException("The request timed out")),
            Command("WbStock", "wb-stock"));

        RunResult result = await executor.ExecuteCommands([], TestContext.Current.CancellationToken);

        Assert.Equal(RunResult.CommandsFailed, result);
        Assert.Equal(["ozon-stock", "wb-stock"], _executed.Order());
    }

    [Fact]
    public async Task Cancellation_stops_the_run_instead_of_counting_as_a_failure()
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        CommandsExecutor executor = CreateExecutor(
            Command("OzonDelivery", "cancels", onExecute: cancellation.Cancel),
            Command("OzonDelivery", "after-cancel"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => executor.ExecuteCommands([], cancellation.Token));

        Assert.Equal(["cancels"], _executed);
    }

    [Fact]
    public async Task Passes_the_cancellation_token_to_commands()
    {
        using CancellationTokenSource cancellation = new();
        RecordingCommand command = Command("OzonStock", "ozon-stock");
        CommandsExecutor executor = CreateExecutor(command);

        await executor.ExecuteCommands([], cancellation.Token);

        Assert.Equal(cancellation.Token, command.ReceivedToken);
    }

    private RecordingCommand Command(string group, string name, Exception? failure = null, Action? onExecute = null) =>
        new(group, name, _executed, failure, onExecute);

    private static CommandsExecutor CreateExecutor(params RecordingCommand[] commands) =>
        new(NullLogger<CommandsExecutor>.Instance, commands);

    private sealed class RecordingCommand(
        string group, string name, ConcurrentQueue<string> executed, Exception? failure, Action? onExecute) : ICommand
    {
        public CancellationToken ReceivedToken { get; private set; }

        public async Task Execute(CancellationToken cancellationToken)
        {
            ReceivedToken = cancellationToken;
            await Task.Yield();
            executed.Enqueue(name);
            onExecute?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();

            if (failure != null)
            {
                throw failure;
            }
        }

        public string GetGroup() => group;
    }
}
