using System.Text.Json;
using IcloudOrganizer.Core.Metadata;

namespace IcloudOrganizer.Core.IntegrationTests;

/// <summary>
/// Paths inside the repo checkout that the integration tests use.
/// </summary>
internal static class RepoPaths
{
    public static string Root { get; } = FindRoot();

    /// <summary>The ExifTool that tools/fetch-exiftool.ps1 or tools/fetch-exiftool.sh downloaded for this OS.</summary>
    public static string ExifTool
    {
        get
        {
            var os = OperatingSystem.IsWindows() ? "windows" : "linux";
            var path = Path.Combine(Root, ".tools", "exiftool", os, Core.Metadata.ExifTool.ExecutableName);
            return File.Exists(path)
                ? path
                : throw new FileNotFoundException("Run tools/fetch-exiftool.ps1 or tools/fetch-exiftool.sh first.", path);
        }
    }

    public static string PinnedExifToolVersion()
    {
        using var pin = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "tools", "exiftool.json")));
        return pin.RootElement.GetProperty("version").GetString()!;
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "IcloudOrganizer.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("The tests must run from inside the repo checkout.");
    }
}
