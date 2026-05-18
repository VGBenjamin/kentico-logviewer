using System.Windows;
using KenticoLogViewer.Services;
using KenticoLogViewer.ViewModels;
using KenticoLogViewer.Views;

namespace KenticoLogViewer;

public partial class App : Application
{
    private MainViewModel? _mainVm;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var connectionStore = new ConnectionStore();
        var repository = new LogRepository();
        var settingsStore = new AppSettingsStore();
        _mainVm = new MainViewModel(connectionStore, repository, settingsStore);

        var mainWindow = new MainWindow(_mainVm, repository, connectionStore);
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mainVm?.SaveSettings();
        base.OnExit(e);
    }
}

