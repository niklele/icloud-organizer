using System.Diagnostics;
using IcloudOrganizer.Core.Metadata;

namespace IcloudOrganizer.Core.IntegrationTests.Metadata;

public class ExifToolTests
{
    [Fact]
    public async Task Downloaded_exiftool_is_the_pinned_version()
    {
        var version = await ExifTool.GetVersionAsync(RepoPaths.ExifTool, TestContext.Current.CancellationToken);

        Assert.Equal(RepoPaths.PinnedExifToolVersion(), version);
    }

    [Fact]
    public async Task Cancellation_kills_a_running_exiftool()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));

        // With -stay_open, ExifTool waits on standard input until it is told to stop.
        var processId = 0;
        var run = ExifTool.RunAsync(
            RepoPaths.ExifTool, ["-stay_open", "True", "-@", "-"], timeout.Token, id => processId = id);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.NotEqual(0, processId);
        Assert.False(IsRunning(processId), "ExifTool is still running after cancellation.");
    }

    [Fact]
    public async Task Cancelled_token_throws_before_starting_exiftool()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ExifTool.GetVersionAsync(RepoPaths.ExifTool, cancelled.Token));
    }

    [Fact]
    public void Locate_prefers_the_path_from_the_environment()
    {
        var previous = Environment.GetEnvironmentVariable(ExifTool.PathVariable);
        try
        {
            Environment.SetEnvironmentVariable(ExifTool.PathVariable, RepoPaths.ExifTool);

            Assert.Equal(RepoPaths.ExifTool, ExifTool.Locate(Path.GetTempPath()));
        }
        finally
        {
            Environment.SetEnvironmentVariable(ExifTool.PathVariable, previous);
        }
    }

    private static bool IsRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
