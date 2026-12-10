using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace IcloudOrganizer.App.UiTests;

public class InvalidOptionsTests
{
    // App.InvalidArgumentsExitCode. The tests do not reference the app's assembly.
    private const int InvalidArgumentsExitCode = 2;

    [Fact]
    public void Missing_option_value_shows_an_error_and_exits_before_creating_the_data_folder()
    {
        DesktopGuard.ThrowIfLocked();
        var dataDir = Path.Combine(Path.GetTempPath(), "IcloudOrganizer.UiTests", Guid.NewGuid().ToString("N"));
        var startInfo = new ProcessStartInfo(AppSession.AppExePath());
        foreach (var arg in new[] { "--data-dir", dataDir, "--folder" })
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var automation = new UIA3Automation();
        using var process = Process.Start(startInfo)!;
        try
        {
            var dialog = automation.FromHandle(WaitForMainWindowHandle(process)).AsWindow();
            var text = dialog.FindFirstDescendant(cf => cf.ByControlType(ControlType.Text))?.Name;
            var ok = dialog.FindFirstDescendant(cf => cf.ByControlType(ControlType.Button))
                ?? throw new InvalidOperationException("The error dialog has no button.");
            ok.AsButton().Invoke();
            var exited = process.WaitForExit(TimeSpan.FromSeconds(10));

            Assert.Contains("'--folder' needs a value", text, StringComparison.Ordinal);
            Assert.True(exited, "The app did not exit.");
            Assert.Equal(InvalidArgumentsExitCode, process.ExitCode);
            Assert.False(Directory.Exists(dataDir), "The app created the data folder.");
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill();
            }
        }
    }

    private static IntPtr WaitForMainWindowHandle(Process process)
    {
        var found = SpinWait.SpinUntil(
            () =>
            {
                process.Refresh();
                return process.MainWindowHandle != IntPtr.Zero;
            },
            TimeSpan.FromSeconds(30));
        return found ? process.MainWindowHandle : throw new InvalidOperationException("The error dialog did not appear.");
    }
}
