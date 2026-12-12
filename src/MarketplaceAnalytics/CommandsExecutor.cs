using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics;

internal enum RunResult
{
    Succeeded,
    CommandsFailed,
}

internal interface ICommandsExecutor
{
    Task<RunResult> ExecuteCommands(IReadOnlyCollection<string> groups, CancellationToken cancellationToken);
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

    public async Task<RunResult> ExecuteCommands(IReadOnlyCollection<string> groups, CancellationToken cancellationToken)
    {
        List<ICommand> commands = SelectCommands(groups);

        // Task.Run: several commands do synchronous database work before their first await,
        // which would otherwise run the groups one after another.
        GroupResult[] results = await Task.WhenAll(commands
            .GroupBy(command => command.GetGroup())
            .Select(group => Task.Run(() => RunGroup(group.ToList(), cancellationToken), cancellationToken)));

        List<string> succeeded = results.SelectMany(result => result.Succeeded).ToList();
        List<string> failed = results.SelectMany(result => result.Failed).ToList();
        List<string> skipped = results.SelectMany(result => result.Skipped).ToList();

        if (failed.Count == 0)
        {
            _logger.LogInformation("Run finished: {SucceededCount} commands succeeded", succeeded.Count);
            return RunResult.Succeeded;
        }

        _logger.LogError(
            "Run finished with failures: {SucceededCount} succeeded, failed: {Failed}, skipped: {Skipped}",
            succeeded.Count, string.Join(", ", failed), skipped.Count == 0 ? "none" : string.Join(", ", skipped));
        return RunResult.CommandsFailed;
    }

    private async Task<GroupResult> RunGroup(List<ICommand> commands, CancellationToken cancellationToken)
    {
        GroupResult result = new();
        foreach (ICommand command in commands)
        {
            string name = command.GetType().Name;
            if (result.Failed.Count > 0)
            {
                result.Skipped.Add(name);
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogInformation("{Command} started", name);
            long started = Stopwatch.GetTimestamp();
            try
            {
                await command.Execute(cancellationToken);
                result.Succeeded.Add(name);
                _logger.LogInformation("{Command} completed in {Elapsed}", name, Stopwatch.GetElapsedTime(started));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                result.Failed.Add(name);
                _logger.LogError(e, "{Command} failed after {Elapsed}", name, Stopwatch.GetElapsedTime(started));
            }
        }

        return result;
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

    private sealed class GroupResult
    {
        public List<string> Succeeded { get; } = [];
        public List<string> Failed { get; } = [];
        public List<string> Skipped { get; } = [];
    }
}
