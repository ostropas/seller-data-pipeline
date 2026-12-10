using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Tests;

public sealed class FileLoggerTests : IDisposable
{
    private static readonly DateTime StartedAt = new(2026, 12, 10, 13, 5, 9);
    private const int ProcessId = 4321;

    private readonly string _logsPath = Path.Combine(Path.GetTempPath(), "marketplace-logs-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Writes_the_exception_of_a_failed_command_to_the_file()
    {
        using (CustomFileLoggerProvider provider = new(_logsPath, StartedAt, ProcessId))
        {
            provider.CreateLogger("Commands").LogError(new InvalidOperationException("Ozon report R-1 was not ready"), "{Command} failed", "OzonPosting");
        }

        string log = ReadLog();
        Assert.Contains("[Error] [Commands] OzonPosting failed", log);
        Assert.Contains("System.InvalidOperationException: Ozon report R-1 was not ready", log);
    }

    [Fact]
    public async Task Keeps_every_line_whole_when_command_groups_log_in_parallel()
    {
        const int groups = 8;
        const int linesPerGroup = 5000;
        using (CustomFileLoggerProvider provider = new(_logsPath, StartedAt, ProcessId))
        {
            await Task.WhenAll(Enumerable.Range(0, groups).Select(group => Task.Run(() =>
            {
                ILogger logger = provider.CreateLogger($"Group{group}");
                for (int line = 0; line < linesPerGroup; line++)
                {
                    logger.LogInformation("line {Line} of a command that runs in parallel", line);
                }
            }, TestContext.Current.CancellationToken)));
        }

        string[] lines = ReadLog().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(groups * linesPerGroup, lines.Length);
        Assert.All(lines, line => Assert.Matches(@"^\[Information\] \[Group\d\] line \d+ of a command that runs in parallel$", line));
    }

    [Fact]
    public void Names_the_file_by_the_start_time_on_a_24_hour_clock_and_the_process()
    {
        using (CustomFileLoggerProvider provider = new(_logsPath, StartedAt, ProcessId))
        {
            provider.CreateLogger("Commands").LogInformation("started");
        }

        Assert.Equal("log_2026_12_10_13_05_09_4321.txt", Path.GetFileName(Assert.Single(Directory.GetFiles(_logsPath))));
    }

    [Fact]
    public void Gives_runs_started_in_the_same_second_their_own_files()
    {
        using CustomFileLoggerProvider first = new(_logsPath, StartedAt, ProcessId);
        using CustomFileLoggerProvider second = new(_logsPath, StartedAt, ProcessId + 1);

        first.CreateLogger("Commands").LogInformation("first run");
        second.CreateLogger("Commands").LogInformation("second run");

        Assert.Equal(2, Directory.GetFiles(_logsPath).Length);
    }

    [Fact]
    public void Drops_entries_logged_after_the_provider_is_disposed()
    {
        CustomFileLoggerProvider provider = new(_logsPath, StartedAt, ProcessId);
        ILogger logger = provider.CreateLogger("Commands");
        logger.LogInformation("before shutdown");
        provider.Dispose();

        logger.LogInformation("after shutdown");

        Assert.Equal("[Information] [Commands] before shutdown" + Environment.NewLine, ReadLog());
    }

    private string ReadLog() => File.ReadAllText(Assert.Single(Directory.GetFiles(_logsPath)));

    public void Dispose()
    {
        if (Directory.Exists(_logsPath))
        {
            Directory.Delete(_logsPath, recursive: true);
        }
    }
}
