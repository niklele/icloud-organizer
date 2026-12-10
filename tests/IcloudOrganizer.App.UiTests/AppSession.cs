using System.Diagnostics;
using System.Reflection;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace IcloudOrganizer.App.UiTests;

/// <summary>
/// Starts the app with a temporary data folder, finds its main window, and saves screenshots.
/// </summary>
public sealed class AppSession : IDisposable
{
    private static readonly TimeSpan WindowTimeout = TimeSpan.FromSeconds(30);

    private readonly Application _app;
    private readonly UIA3Automation _automation = new();

    private AppSession(Application app, Window mainWindow, string dataDir)
    {
        _app = app;
        MainWindow = mainWindow;
        DataDir = dataDir;
    }

    public Window MainWindow { get; }

    public string DataDir { get; }

    public static AppSession Start(params string[] extraArgs)
    {
        DesktopGuard.ThrowIfLocked();

        var dataDir = Path.Combine(Path.GetTempPath(), "IcloudOrganizer.UiTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataDir);

        var args = new List<string> { "--data-dir", dataDir, "--place-search", "fake" };
        args.AddRange(extraArgs);
        var startInfo = new ProcessStartInfo(AppExePath());
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        var app = Application.Launch(startInfo);
        var automation = new UIA3Automation();
        var window = app.GetMainWindow(automation, WindowTimeout)
            ?? throw new InvalidOperationException("The app's main window did not appear.");
        automation.Dispose();
        return new AppSession(app, window, dataDir);
    }

    public AutomationElement Find(string automationId) =>
        MainWindow.FindFirstDescendant(cf => cf.ByAutomationId(automationId))
        ?? throw new InvalidOperationException($"No element with AutomationId '{automationId}'.");

    /// <summary>
    /// Saves a screenshot of the main window under TestResults/screenshots and returns its path.
    /// The window renders itself into the image, so other windows on top of it do not show.
    /// </summary>
    public string Screenshot(string name)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "TestResults", "screenshots");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{name}.png");
        WindowCapture.SaveToPng(MainWindow.Properties.NativeWindowHandle.Value, path);
        return path;
    }

    public void Dispose()
    {
        _app.Close();
        if (!_app.HasExited)
        {
            _app.Kill();
        }

        _app.Dispose();
        _automation.Dispose();
        try
        {
            Directory.Delete(DataDir, recursive: true);
        }
        catch (IOException)
        {
            // The app can still hold its log file for a moment after it exits.
        }
    }

    private static string AppExePath()
    {
        var path = typeof(AppSession).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "AppExePath").Value!;
        return File.Exists(path)
            ? path
            : throw new FileNotFoundException("Build the app before running the UI tests.", path);
    }
}
