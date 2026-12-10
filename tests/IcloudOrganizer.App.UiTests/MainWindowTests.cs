namespace IcloudOrganizer.App.UiTests;

public class MainWindowTests
{
    [Fact]
    public void Starts_with_no_folder_open()
    {
        using var session = AppSession.Start();

        var status = session.Find("StatusText").Name;
        session.Screenshot("main-window-empty");

        Assert.Equal("No folder open", status);
        Assert.Equal("iCloud Organizer", session.MainWindow.Title);
    }

    [Fact]
    public void Shows_the_folder_from_the_command_line()
    {
        using var session = AppSession.Start("--folder", "C:\\scans");

        var status = session.Find("StatusText").Name;

        Assert.Equal("Folder: C:\\scans", status);
    }

    [Fact]
    public void Writes_its_log_into_the_data_folder()
    {
        using var session = AppSession.Start();

        var logs = Path.Combine(session.DataDir, "logs");

        Assert.True(Directory.Exists(logs), $"Expected a logs folder in {session.DataDir}");
    }
}
