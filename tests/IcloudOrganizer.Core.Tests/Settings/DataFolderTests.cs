using IcloudOrganizer.Core.Settings;

namespace IcloudOrganizer.Core.Tests.Settings;

public class DataFolderTests
{
    [Fact]
    public void Resolve_without_override_uses_app_folder_under_local_app_data()
    {
        var localAppData = Path.Combine(Path.GetTempPath(), "local");

        var result = DataFolder.Resolve(null, localAppData);

        Assert.Equal(Path.Combine(localAppData, DataFolder.AppFolderName), result);
    }

    [Fact]
    public void Resolve_with_override_returns_full_path_of_override()
    {
        var result = DataFolder.Resolve("relative-data", "/unused");

        Assert.Equal(Path.GetFullPath("relative-data"), result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Resolve_without_any_folder_throws(string? localAppData)
    {
        Assert.Throws<ArgumentException>(() => DataFolder.Resolve(null, localAppData!));
    }
}
