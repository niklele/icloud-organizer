using System.Diagnostics;

namespace IcloudOrganizer.Core.Metadata;

/// <summary>
/// Finds and runs the ExifTool executable.
/// </summary>
public static class ExifTool
{
    /// <summary>Names an ExifTool executable to use instead of the one next to the app.</summary>
    public const string PathVariable = "ICLOUD_ORGANIZER_EXIFTOOL";

    /// <summary>The executable's file name on the current operating system.</summary>
    public static string ExecutableName => OperatingSystem.IsWindows() ? "exiftool.exe" : "exiftool";

    /// <summary>
    /// Returns the ExifTool path from <see cref="PathVariable"/> when it is set, or the executable in
    /// <paramref name="baseDirectory"/> otherwise.
    /// </summary>
    public static string Locate(string baseDirectory)
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(PathVariable);
        var path = string.IsNullOrWhiteSpace(fromEnvironment)
            ? Path.Combine(baseDirectory, ExecutableName)
            : fromEnvironment;
        return File.Exists(path)
            ? path
            : throw new FileNotFoundException("ExifTool was not found.", path);
    }

    /// <summary>Runs <c>exiftool -ver</c> and returns the version that it prints.</summary>
    public static async Task<string> GetVersionAsync(string executablePath, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(executablePath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add("-ver");

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start {executablePath}.");
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return process.ExitCode == 0
            ? output.Trim()
            : throw new InvalidOperationException($"ExifTool exited with code {process.ExitCode}.");
    }
}
