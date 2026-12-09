using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

public sealed class CommandsExecutorTests
{
    private readonly ConcurrentQueue<string> _executed = new();

    [Fact]
    public async Task Runs_every_command_when_no_groups_are_given()
    {
        CommandsExecutor executor = CreateExecutor(("OzonStock", "ozon-stock"), ("WbStock", "wb-stock"), ("WbSale", "wb-sale"));

        await executor.ExecuteCommands([]);

        Assert.Equal(["ozon-stock", "wb-sale", "wb-stock"], _executed.Order());
    }

    [Fact]
    public async Task Runs_only_the_requested_groups()
    {
        CommandsExecutor executor = CreateExecutor(("OzonStock", "ozon-stock"), ("WbStock", "wb-stock"), ("WbSale", "wb-sale"));

        await executor.ExecuteCommands(["WbStock", "OzonStock"]);

        Assert.Equal(["ozon-stock", "wb-stock"], _executed.Order());
    }

    [Fact]
    public async Task Runs_the_commands_of_a_group_in_registration_order()
    {
        CommandsExecutor executor = CreateExecutor(("OzonDelivery", "first"), ("OzonDelivery", "second"), ("OzonDelivery", "third"));

        await executor.ExecuteCommands(["OzonDelivery"]);

        Assert.Equal(["first", "second", "third"], _executed);
    }

    [Fact]
    public async Task Rejects_unknown_groups_before_running_anything()
    {
        CommandsExecutor executor = CreateExecutor(("OzonStock", "ozon-stock"), ("WbStock", "wb-stock"));

        UsageException error = await Assert.ThrowsAsync<UsageException>(
            () => executor.ExecuteCommands(["WbStock", "WbCampaign"]));

        Assert.Contains("WbCampaign", error.Message);
        Assert.Contains("Available: OzonStock, WbStock", error.Message);
        Assert.Empty(_executed);
    }

    private CommandsExecutor CreateExecutor(params (string Group, string Name)[] commands) =>
        new(NullLogger<CommandsExecutor>.Instance,
            commands.Select(command => new RecordingCommand(command.Group, command.Name, _executed)).ToList());

    private sealed class RecordingCommand(string group, string name, ConcurrentQueue<string> executed) : ICommand
    {
        public async Task Execute()
        {
            await Task.Yield();
            executed.Enqueue(name);
        }

        public string GetGroup() => group;
    }
}
