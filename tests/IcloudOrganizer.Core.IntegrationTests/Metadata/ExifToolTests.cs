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
}
