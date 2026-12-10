using IcloudOrganizer.Core.Settings;

namespace IcloudOrganizer.Core.Tests.Settings;

public class CommandLineOptionsTests
{
    [Fact]
    public void Parse_with_no_arguments_returns_no_options()
    {
        var options = CommandLineOptions.Parse([]);

        Assert.Equal(new CommandLineOptions(null, null, null), options);
    }

    [Fact]
    public void Parse_reads_every_option_in_any_order()
    {
        var options = CommandLineOptions.Parse(
            ["--place-search", "fake", "--folder", "scans dir", "--data-dir", "data"]);

        Assert.Equal(new CommandLineOptions("scans dir", "data", "fake"), options);
    }

    [Theory]
    [InlineData("--data-dir")]
    [InlineData("--folder", "--data-dir", "data")]
    [InlineData("--folder", "a", "--folder", "b")]
    [InlineData("--unknown", "x")]
    [InlineData("scans")]
    [InlineData("--place-search", "photon")]
    public void Parse_rejects_invalid_arguments(params string[] args)
    {
        Assert.Throws<CommandLineException>(() => CommandLineOptions.Parse(args));
    }
}
