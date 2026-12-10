using System.Globalization;
using System.IO;
using System.Windows;
using IcloudOrganizer.Core.Settings;
using IcloudOrganizer.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace IcloudOrganizer.App;

public partial class App : Application
{
    /// <summary>The exit code when the command line options are invalid.</summary>
    public const int InvalidArgumentsExitCode = 2;

    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        CommandLineOptions options;
        try
        {
            options = CommandLineOptions.Parse(e.Args);
        }
        catch (CommandLineException ex)
        {
            // A WinExe has no console, so a dialog reports the error before anything is created.
            MessageBox.Show($"{ex.Message}\n\n{CommandLineOptions.Usage}", "iCloud Organizer", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(InvalidArgumentsExitCode);
            return;
        }

        var dataFolder = DataFolder.Resolve(options.DataDir);
        Directory.CreateDirectory(dataFolder);

        _services = ConfigureServices(dataFolder);
        var logger = _services.GetRequiredService<ILogger<App>>();
        LogStarting(logger, dataFolder);

        var viewModel = _services.GetRequiredService<MainViewModel>();
        viewModel.OpenFolder = options.Folder;

        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider ConfigureServices(string dataFolder)
    {
        var serilog = new LoggerConfiguration()
            .WriteTo.File(
                Path.Combine(dataFolder, "logs", "app-.log"),
                formatProvider: CultureInfo.InvariantCulture,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .CreateLogger();

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddSerilog(serilog, dispose: true));
        services.AddSingleton(_ => new MainViewModel(dataFolder));
        return services.BuildServiceProvider();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting with data folder {DataFolder}")]
    private static partial void LogStarting(ILogger logger, string dataFolder);
}
