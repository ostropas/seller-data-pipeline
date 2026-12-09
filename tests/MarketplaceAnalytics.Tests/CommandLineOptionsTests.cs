namespace MarketplaceAnalytics.Tests;

public sealed class CommandLineOptionsTests
{
    [Fact]
    public void Defaults_to_config_json_and_every_group()
    {
        CommandLineOptions options = CommandLineOptions.Parse([]);

        Assert.Equal("config.json", options.ConfigPath);
        Assert.Empty(options.Groups);
        Assert.False(options.ShowHelp);
        Assert.False(options.IsLegacyForm);
    }

    [Theory]
    [InlineData("--config", "store.json", "--groups", "OzonStock")]
    [InlineData("-c", "store.json", "-g", "OzonStock")]
    [InlineData("--config=store.json", "--groups=OzonStock")]
    public void Reads_the_config_and_groups_options(params string[] args)
    {
        CommandLineOptions options = CommandLineOptions.Parse(args);

        Assert.Equal("store.json", options.ConfigPath);
        Assert.Equal(["OzonStock"], options.Groups);
    }

    [Fact]
    public void Splits_groups_on_commas_and_semicolons_across_repeated_options()
    {
        CommandLineOptions options = CommandLineOptions.Parse(
            ["--groups", "OzonStock, WbStock;WbSale", "--groups", "OzonStock,WbOrder"]);

        Assert.Equal(["OzonStock", "WbStock", "WbSale", "WbOrder"], options.Groups);
    }

    [Fact]
    public void Recognises_help()
    {
        Assert.True(CommandLineOptions.Parse(["--help"]).ShowHelp);
        Assert.True(CommandLineOptions.Parse(["-h"]).ShowHelp);
    }

    [Theory]
    [InlineData("--verbose")]
    [InlineData("--config")]
    [InlineData("--config", "--groups", "OzonStock")]
    [InlineData("--config", "a.json", "--config", "b.json")]
    [InlineData("--config=")]
    [InlineData("--groups", "")]
    [InlineData("--groups=,;")]
    [InlineData("--groups", "OzonStock", "config.json")]
    public void Rejects_invalid_named_arguments(params string[] args)
    {
        Assert.Throws<UsageException>(() => CommandLineOptions.Parse(args));
    }

    [Fact]
    public void Accepts_the_legacy_positional_form()
    {
        CommandLineOptions options = CommandLineOptions.Parse(["store.json", "OzonStock;WbStock"]);

        Assert.True(options.IsLegacyForm);
        Assert.Equal("store.json", options.ConfigPath);
        Assert.Equal(["OzonStock", "WbStock"], options.Groups);
        Assert.Equal("--config store.json --groups OzonStock,WbStock", options.ToNamedForm());
    }

    [Fact]
    public void Legacy_form_without_groups_runs_every_group()
    {
        CommandLineOptions options = CommandLineOptions.Parse(["store.json"]);

        Assert.True(options.IsLegacyForm);
        Assert.Empty(options.Groups);
        Assert.Equal("--config store.json", options.ToNamedForm());
    }

    [Theory]
    [InlineData("store.json", "OzonStock", "extra")]
    [InlineData("store.json", "--groups", "OzonStock")]
    [InlineData("store.json", ";")]
    [InlineData(" ")]
    public void Rejects_invalid_legacy_arguments(params string[] args)
    {
        Assert.Throws<UsageException>(() => CommandLineOptions.Parse(args));
    }

    [Fact]
    public void Resolves_an_existing_absolute_path_as_given()
    {
        string path = Path.GetTempFileName();
        try
        {
            CommandLineOptions options = CommandLineOptions.Parse(["--config", path]);

            Assert.Equal(path, options.ResolveConfigPath());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Finds_a_relative_path_next_to_the_program()
    {
        string name = $"{Guid.NewGuid():N}.json";
        string path = Path.Combine(AppContext.BaseDirectory, name);
        File.WriteAllText(path, "{}");
        try
        {
            CommandLineOptions options = CommandLineOptions.Parse(["--config", name]);

            Assert.Equal(path, options.ResolveConfigPath());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("missing.json")]
    [InlineData("/missing/config.json")]
    public void Reports_a_missing_config_file(string path)
    {
        CommandLineOptions options = CommandLineOptions.Parse(["--config", path]);

        UsageException error = Assert.Throws<UsageException>(options.ResolveConfigPath);
        Assert.StartsWith("Configuration file not found", error.Message);
    }
}
