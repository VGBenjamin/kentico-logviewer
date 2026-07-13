using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KenticoLogViewer.Helpers;
using KenticoLogViewer.Models;
using KenticoLogViewer.Services;

namespace KenticoLogViewer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IConnectionStore _connectionStore;
    private readonly ILogRepository _repository;
    private readonly IAppSettingsStore _settingsStore;
    private readonly DispatcherTimer _refreshTimer;

    private System.Threading.CancellationTokenSource? _loadCts;

    public ObservableCollection<ConnectionConfig> Connections { get; } = [];
    public ObservableCollection<EventLogEntry> Logs { get; } = [];
    public ObservableCollection<EventLogEntry> SelectedLogs { get; } = [];

    public FilterPanelViewModel Filter { get; } = new();

    [ObservableProperty] private ConnectionConfig? _selectedConnection;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _lastRefresh = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private bool _autoRefreshEnabled;
    [ObservableProperty] private int _autoRefreshInterval = 30;
    [ObservableProperty] private bool _showAdvancedFilters;
    [ObservableProperty] private bool _sinceLastStartEnabled;

    [ObservableProperty] private int _currentPage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand))]
    [NotifyCanExecuteChangedFor(nameof(FirstPageCommand))]
    private bool _canGoPrevious;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private bool _canGoNext;

    public string PageInfo => $"Page {CurrentPage + 1}";

    partial void OnCurrentPageChanged(int value) => OnPropertyChanged(nameof(PageInfo));

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    public int[] RefreshIntervals { get; } = [5, 10, 30, 60];

    public MainViewModel(IConnectionStore connectionStore, ILogRepository repository, IAppSettingsStore settingsStore)
    {
        _connectionStore = connectionStore;
        _repository = repository;
        _settingsStore = settingsStore;

        _refreshTimer = new DispatcherTimer();
        _refreshTimer.Tick += async (_, _) => await LoadLogsAsync();

        Filter.FilterChanged += async (_, _) => await ReloadFirstPageAsync();

        LoadConnections();
        RestoreSettings();
    }

    public void SaveSettings()
    {
        var settings = new AppSettings
        {
            SelectedConnectionId = SelectedConnection?.Id,
            AutoRefreshEnabled = AutoRefreshEnabled,
            AutoRefreshInterval = AutoRefreshInterval,
            ShowAdvancedFilters = ShowAdvancedFilters,
            SinceLastStartEnabled = SinceLastStartEnabled,
            EventIdMinFilter = Filter.EventIdMinFilter,
            EventIdMaxFilter = Filter.EventIdMaxFilter,
            FilterTypeE = Filter.FilterTypeE,
            FilterTypeW = Filter.FilterTypeW,
            FilterTypeI = Filter.FilterTypeI,
            DateFrom = Filter.DateFrom,
            DateFromTimeStr = Filter.DateFromTimeStr,
            DateTo = Filter.DateTo,
            DateToTimeStr = Filter.DateToTimeStr,
            SourceFilter = Filter.SourceFilter,
            EventCodeFilter = Filter.EventCodeFilter,
            EventDescriptionFilter = Filter.EventDescriptionFilter,
            UserIdFilter = Filter.UserIdFilter,
            UserNameFilter = Filter.UserNameFilter,
            IpAddressFilter = Filter.IpAddressFilter,
            EventUrlFilter = Filter.EventUrlFilter,
            EventMachineNameFilter = Filter.EventMachineNameFilter,
            EventUserAgentFilter = Filter.EventUserAgentFilter,
            EventUrlReferrerFilter = Filter.EventUrlReferrerFilter,
        };

        _settingsStore.Save(settings);
    }

    private void RestoreSettings()
    {
        var s = _settingsStore.Load();

        AutoRefreshInterval = s.AutoRefreshInterval;
        ShowAdvancedFilters = s.ShowAdvancedFilters;
        SinceLastStartEnabled = s.SinceLastStartEnabled;

        Filter.EventIdMinFilter = s.EventIdMinFilter;
        Filter.EventIdMaxFilter = s.EventIdMaxFilter;
        Filter.FilterTypeE = s.FilterTypeE;
        Filter.FilterTypeW = s.FilterTypeW;
        Filter.FilterTypeI = s.FilterTypeI;
        Filter.DateFrom = s.DateFrom;
        Filter.DateFromTimeStr = s.DateFromTimeStr;
        Filter.DateTo = s.DateTo;
        Filter.DateToTimeStr = s.DateToTimeStr;
        Filter.SourceFilter = s.SourceFilter;
        Filter.EventCodeFilter = s.EventCodeFilter;
        Filter.EventDescriptionFilter = s.EventDescriptionFilter;
        Filter.UserIdFilter = s.UserIdFilter;
        Filter.UserNameFilter = s.UserNameFilter;
        Filter.IpAddressFilter = s.IpAddressFilter;
        Filter.EventUrlFilter = s.EventUrlFilter;
        Filter.EventMachineNameFilter = s.EventMachineNameFilter;
        Filter.EventUserAgentFilter = s.EventUserAgentFilter;
        Filter.EventUrlReferrerFilter = s.EventUrlReferrerFilter;

        // Restore selected connection after filters so the initial load uses restored filters
        if (s.SelectedConnectionId is not null)
        {
            var match = Connections.FirstOrDefault(c => c.Id == s.SelectedConnectionId);
            if (match is not null)
                SelectedConnection = match;
        }

        // Enable auto-refresh last to avoid premature timer start
        AutoRefreshEnabled = s.AutoRefreshEnabled;
    }

    private void LoadConnections()
    {
        Connections.Clear();
        foreach (var c in _connectionStore.Load())
            Connections.Add(c);

        SelectedConnection = Connections.FirstOrDefault();
    }

    partial void OnSelectedConnectionChanged(ConnectionConfig? value)
    {
        if (value is not null)
            _ = ReloadFirstPageAsync();
    }

    partial void OnAutoRefreshEnabledChanged(bool value)
    {
        if (value)
        {
            _refreshTimer.Interval = TimeSpan.FromSeconds(AutoRefreshInterval);
            _refreshTimer.Start();
        }
        else
        {
            _refreshTimer.Stop();
        }
    }

    partial void OnAutoRefreshIntervalChanged(int value)
    {
        _refreshTimer.Interval = TimeSpan.FromSeconds(value);
    }

    [RelayCommand]
    private async Task Refresh() => await LoadLogsAsync();

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private async Task NextPage()
    {
        CurrentPage++;
        await LoadLogsAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private async Task PreviousPage()
    {
        if (CurrentPage == 0) return;
        CurrentPage--;
        await LoadLogsAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private async Task FirstPage()
    {
        if (CurrentPage == 0) return;
        CurrentPage = 0;
        await LoadLogsAsync();
    }

    [RelayCommand]
    private void ResetFilters()
    {
        SinceLastStartEnabled = false;
        Filter.Reset();
    }

    [RelayCommand]
    private void ToggleAdvancedFilters() => ShowAdvancedFilters = !ShowAdvancedFilters;

    partial void OnSinceLastStartEnabledChanged(bool value)
    {
        _ = ReloadFirstPageAsync();
    }

    private async Task ReloadFirstPageAsync()
    {
        CurrentPage = 0;
        await LoadLogsAsync();
    }

    [RelayCommand]
    private void CopySelected()
    {
        if (SelectedLogs.Count == 0) return;
        var text = ClipboardFormatter.Format(SelectedLogs);
        Clipboard.SetText(text);
    }

    [RelayCommand]
    private void ReloadConnections() => LoadConnections();

    private async Task LoadLogsAsync()
    {
        if (SelectedConnection is null) return;

        _loadCts?.Cancel();
        _loadCts = new System.Threading.CancellationTokenSource();
        var token = _loadCts.Token;

        IsLoading = true;
        StatusMessage = "Loading…";

        string connectionString;
        try
        {
            connectionString = DpapiHelper.Decrypt(SelectedConnection.EncryptedConnectionString);
        }
        catch
        {
            StatusMessage = "Error: invalid connection string.";
            IsLoading = false;
            return;
        }

        try
        {
            var filter = Filter.BuildFilter();

            if (SinceLastStartEnabled)
            {
                var startTime = await _repository.GetLastAppStartTimeAsync(
                    connectionString,
                    SelectedConnection.TableName,
                    SelectedConnection.CommandTimeout,
                    token);

                if (startTime is not null)
                    filter.DateFrom = startTime.Value;
            }
            var pageSize = SelectedConnection.MaxRows;
            var results = await _repository.GetLogsAsync(
                connectionString,
                SelectedConnection.TableName,
                pageSize,
                filter,
                SelectedConnection.CommandTimeout,
                CurrentPage,
                token);

            if (token.IsCancellationRequested) return;

            Logs.Clear();
            foreach (var entry in results)
                Logs.Add(entry);

            // A full page means there may be more rows to load
            CanGoNext = Logs.Count == pageSize;
            CanGoPrevious = CurrentPage > 0;

            ErrorMessage = string.Empty;
            LastRefresh = $"Last update: {DateTime.Now:HH:mm:ss}";
            StatusMessage = Logs.Count == 0
                ? "No data matching filters."
                : $"Page {CurrentPage + 1} — {Logs.Count} entrie(s)";
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer request — ignore
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            StatusMessage = "Error while loading.";
        }
        finally
        {
            if (!token.IsCancellationRequested)
                IsLoading = false;
        }
    }
}
