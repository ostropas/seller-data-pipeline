namespace MarketplaceAnalytics;

internal sealed class UsageException(string message) : Exception(message);

internal sealed record CommandLineOptions(string ConfigPath, IReadOnlyList<string> Groups, bool ShowHelp, bool IsLegacyForm)
{
    public const string DefaultConfigPath = "config.json";

    public const string Usage =
        """
        Usage: MarketplaceAnalytics [--config <path>] [--groups <group>[,<group>...]]

        Options:
          -c, --config <path>    Configuration file (default: config.json). A relative path is
                                 looked up in the current folder, then next to the program.
          -g, --groups <groups>  Command groups to run, separated by commas or semicolons.
                                 Can be repeated. Default: every configured group.
          -h, --help             Show this help.

        Example:
          MarketplaceAnalytics --config config.json --groups OzonStock,WbStock

        Deprecated form, still accepted: MarketplaceAnalytics <config> ["<group>;<group>..."]
        """;

    private static readonly char[] GroupSeparators = [',', ';'];

    public static CommandLineOptions Parse(IReadOnlyList<string> args)
    {
        if (args.Count > 0 && !args[0].StartsWith('-'))
        {
            return ParseLegacy(args);
        }

        string? configPath = null;
        List<string> groups = [];
        bool showHelp = false;

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            string name = arg;
            string? inlineValue = null;

            int equalsIndex = arg.IndexOf('=');
            if (arg.StartsWith('-') && equalsIndex > 0)
            {
                name = arg[..equalsIndex];
                inlineValue = arg[(equalsIndex + 1)..];
            }

            switch (name)
            {
                case "-h":
                case "--help":
                    showHelp = true;
                    break;

                case "-c":
                case "--config":
                    if (configPath != null)
                    {
                        throw new UsageException("The --config option is given more than once.");
                    }
                    configPath = inlineValue ?? ReadValue(args, ref i, name);
                    break;

                case "-g":
                case "--groups":
                    groups.AddRange(SplitGroups(inlineValue ?? ReadValue(args, ref i, name), $"{name} option"));
                    break;

                default:
                    if (!arg.StartsWith('-'))
                    {
                        throw new UsageException(
                            $"Unexpected argument '{arg}'. Use --config <path> and --groups <groups>.");
                    }
                    throw new UsageException($"Unknown option '{name}'.");
            }
        }

        if (configPath != null && string.IsNullOrWhiteSpace(configPath))
        {
            throw new UsageException("The --config option needs a file path.");
        }

        return new CommandLineOptions(configPath ?? DefaultConfigPath, groups.Distinct().ToList(), showHelp, IsLegacyForm: false);
    }

    public string ResolveConfigPath()
    {
        if (Path.IsPathRooted(ConfigPath))
        {
            return File.Exists(ConfigPath) ? ConfigPath : throw ConfigNotFound(ConfigPath);
        }

        string fromCurrentFolder = Path.GetFullPath(ConfigPath);
        string fromProgramFolder = Path.GetFullPath(ConfigPath, AppContext.BaseDirectory);

        // The legacy form always read the file next to the program; keep that for existing schedulers.
        string[] candidates = IsLegacyForm
            ? [fromProgramFolder, fromCurrentFolder]
            : [fromCurrentFolder, fromProgramFolder];

        return candidates.FirstOrDefault(File.Exists) ?? throw ConfigNotFound(candidates[0]);
    }

    public string ToNamedForm() =>
        Groups.Count == 0
            ? $"--config {ConfigPath}"
            : $"--config {ConfigPath} --groups {string.Join(',', Groups)}";

    private static CommandLineOptions ParseLegacy(IReadOnlyList<string> args)
    {
        if (args.Count > 2 || args.Any(arg => arg.StartsWith('-')))
        {
            throw new UsageException(
                "Positional arguments can't be mixed with options or exceed <config> [<groups>]. " +
                "Use --config <path> and --groups <groups>.");
        }

        if (string.IsNullOrWhiteSpace(args[0]))
        {
            throw new UsageException("The configuration file path is empty.");
        }

        List<string> groups = args.Count == 2 ? SplitGroups(args[1], "groups argument") : [];
        return new CommandLineOptions(args[0], groups.Distinct().ToList(), ShowHelp: false, IsLegacyForm: true);
    }

    private static List<string> SplitGroups(string value, string source)
    {
        List<string> groups = value
            .Split(GroupSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        return groups.Count > 0
            ? groups
            : throw new UsageException($"The {source} has no group names.");
    }

    private static UsageException ConfigNotFound(string path) =>
        new($"Configuration file not found: {path}");

    private static string ReadValue(IReadOnlyList<string> args, ref int index, string name)
    {
        if (index + 1 >= args.Count || args[index + 1].StartsWith('-'))
        {
            throw new UsageException($"The {name} option needs a value.");
        }

        index++;
        return args[index];
    }
}
