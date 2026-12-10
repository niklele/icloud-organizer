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
        var (exitCode, output) = await RunAsync(executablePath, ["-ver"], cancellationToken).ConfigureAwait(false);
        return exitCode == 0
            ? output.Trim()
            : throw new InvalidOperationException($"ExifTool exited with code {exitCode}.");
    }

    /// <summary>
    /// Runs ExifTool once and returns its exit code and standard output. Cancellation kills the process
    /// and waits for it to exit before the method throws.
    /// <paramref name="started"/> receives the process ID, so tests can check that the process is gone.
    /// </summary>
    internal static async Task<(int ExitCode, string Output)> RunAsync(
        string executablePath,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken,
        Action<int>? started = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var startInfo = new ProcessStartInfo(executablePath)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start {executablePath}.");
        started?.Invoke(process.Id);
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            await error.ConfigureAwait(false);
            return (process.ExitCode, await output.ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }
}
