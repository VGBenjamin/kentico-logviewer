namespace KenticoLogViewer.Models;

public class AppSettings
{
    // Connection
    public string? SelectedConnectionId { get; set; }

    // Auto-refresh
    public bool AutoRefreshEnabled { get; set; }
    public int AutoRefreshInterval { get; set; } = 30;

    // UI toggles
    public bool ShowAdvancedFilters { get; set; }
    public bool SinceLastStartEnabled { get; set; }

    // Filters
    public string EventIdMinFilter { get; set; } = string.Empty;
    public string EventIdMaxFilter { get; set; } = string.Empty;
    public bool FilterTypeE { get; set; }
    public bool FilterTypeW { get; set; }
    public bool FilterTypeI { get; set; }
    public DateTime? DateFrom { get; set; }
    public string DateFromTimeStr { get; set; } = "00:00:00";
    public DateTime? DateTo { get; set; }
    public string DateToTimeStr { get; set; } = "23:59:59";
    public string SourceFilter { get; set; } = string.Empty;
    public string EventCodeFilter { get; set; } = string.Empty;
    public string EventDescriptionFilter { get; set; } = string.Empty;
    public string UserIdFilter { get; set; } = string.Empty;
    public string UserNameFilter { get; set; } = string.Empty;
    public string IpAddressFilter { get; set; } = string.Empty;
    public string EventUrlFilter { get; set; } = string.Empty;
    public string EventMachineNameFilter { get; set; } = string.Empty;
    public string EventUserAgentFilter { get; set; } = string.Empty;
    public string EventUrlReferrerFilter { get; set; } = string.Empty;
}
