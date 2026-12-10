using System.ComponentModel;

namespace IcloudOrganizer.ViewModels.Tests;

public class MainViewModelTests
{
    [Fact]
    public void Status_without_folder_says_no_folder_is_open()
    {
        var viewModel = new MainViewModel("data");

        Assert.Equal(MainViewModel.NoFolderStatus, viewModel.Status);
    }

    [Fact]
    public void Setting_open_folder_updates_status_and_raises_change()
    {
        var viewModel = new MainViewModel("data");
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.OpenFolder = "scans";

        Assert.Equal("Folder: scans", viewModel.Status);
        Assert.Contains(nameof(MainViewModel.Status), changed);
    }
}
