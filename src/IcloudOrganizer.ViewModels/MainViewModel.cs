using CommunityToolkit.Mvvm.ComponentModel;

namespace IcloudOrganizer.ViewModels;

/// <summary>
/// The main window: which folder is open and the status line.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    public const string NoFolderStatus = "No folder open";

    public MainViewModel(string dataFolder)
    {
        DataFolder = dataFolder;
    }

    /// <summary>The folder that holds settings, backups, and logs.</summary>
    public string DataFolder { get; }

    public string Title { get; } = "iCloud Organizer";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private string? _openFolder;

    public string Status => OpenFolder is null ? NoFolderStatus : $"Folder: {OpenFolder}";
}
