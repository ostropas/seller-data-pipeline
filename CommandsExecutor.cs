using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics;

internal interface ICommandsExecutor
{
    Task ExecuteCommands(IReadOnlyCollection<string> groups);
}

internal sealed class CommandsExecutor : ICommandsExecutor
{
    private readonly IEnumerable<ICommand> _commands;
    private readonly ILogger<CommandsExecutor> _logger;

    public CommandsExecutor(ILogger<CommandsExecutor> logger, IEnumerable<ICommand> commands)
    {
        _logger = logger;
        _commands = commands;
    }

    public async Task ExecuteCommands(IReadOnlyCollection<string> groups)
    {
        List<ICommand> commands = SelectCommands(groups);

        _logger.LogInformation("Start execute");

        List<Task> tasks = commands
            .GroupBy(command => command.GetGroup())
            .Select(group => Task.Run(async () =>
            {
                foreach (ICommand command in group)
                {
                    _logger.LogInformation("{Command} start", command.GetType().Name);
                    await command.Execute();
                    _logger.LogInformation("{Command} completed", command.GetType().Name);
                }
            }))
            .ToList();

        await Task.WhenAll(tasks);
        _logger.LogInformation("Complete execute");
    }

    private List<ICommand> SelectCommands(IReadOnlyCollection<string> groups)
    {
        List<ICommand> commands = _commands.ToList();
        if (groups.Count == 0)
        {
            return commands;
        }

        HashSet<string> available = commands.Select(command => command.GetGroup()).ToHashSet();
        List<string> missing = groups.Where(group => !available.Contains(group)).ToList();
        if (missing.Count > 0)
        {
            throw new UsageException(
                $"Unknown or not configured command groups: {string.Join(", ", missing)}. " +
                $"Available: {string.Join(", ", available.Order())}.");
        }

        return commands.Where(command => groups.Contains(command.GetGroup())).ToList();
    }
}
