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
    private readonly UIA3Automation _automation;

    private AppSession(Application app, UIA3Automation automation, Window mainWindow, string dataDir)
    {
        _app = app;
        _automation = automation;
        MainWindow = mainWindow;
        DataDir = dataDir;
    }

    public Window MainWindow { get; }

    public string DataDir { get; }

    public static AppSession Start(params string[] extraArgs)
    {
        DesktopGuard.ThrowIfLocked();

        var startInfo = new ProcessStartInfo(AppExePath());
        var dataDir = Path.Combine(Path.GetTempPath(), "IcloudOrganizer.UiTests", Guid.NewGuid().ToString("N"));
        foreach (var arg in new[] { "--data-dir", dataDir, "--place-search", "fake" }.Concat(extraArgs))
        {
            startInfo.ArgumentList.Add(arg);
        }

        Directory.CreateDirectory(dataDir);
        var automation = new UIA3Automation();
        Application? app = null;
        try
        {
            app = Application.Launch(startInfo);
            var window = app.GetMainWindow(automation, WindowTimeout)
                ?? throw new InvalidOperationException("The app's main window did not appear.");
            return new AppSession(app, automation, window, dataDir);
        }
        catch
        {
            Stop(app, automation, dataDir);
            throw;
        }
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

    public void Dispose() => Stop(_app, _automation, DataDir);

    /// <summary>Closes the app, or kills it if it does not close, then frees the automation and the data folder.</summary>
    private static void Stop(Application? app, UIA3Automation automation, string dataDir)
    {
        try
        {
            if (app is not null)
            {
                try
                {
                    app.Close(killIfCloseFails: true);
                }
                finally
                {
                    app.Dispose();
                }
            }
        }
        finally
        {
            automation.Dispose();
            try
            {
                Directory.Delete(dataDir, recursive: true);
            }
            catch (IOException)
            {
                // The app can still hold its log file for a moment after it exits.
            }
        }
    }

    internal static string AppExePath()
    {
        var path = typeof(AppSession).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "AppExePath").Value!;
        return File.Exists(path)
            ? path
            : throw new FileNotFoundException("Build the app before running the UI tests.", path);
    }
}
