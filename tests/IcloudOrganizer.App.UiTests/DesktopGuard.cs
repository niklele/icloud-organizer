using System.Diagnostics;

namespace IcloudOrganizer.App.UiTests;

/// <summary>
/// UI Automation and screenshots need an unlocked desktop. Windows runs LogonUI.exe while it is locked.
/// </summary>
internal static class DesktopGuard
{
    public static void ThrowIfLocked()
    {
        if (Process.GetProcessesByName("LogonUI").Length > 0)
        {
            throw new InvalidOperationException("The desktop is locked. Unlock it and run the UI tests again.");
        }
    }
}
