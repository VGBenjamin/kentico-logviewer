using KenticoLogViewer.Models;

namespace KenticoLogViewer.Services;

public interface ILogRepository
{
    Task<IReadOnlyList<EventLogEntry>> GetLogsAsync(
        string connectionString,
        string tableName,
        int pageSize,
        LogFilter filter,
        int commandTimeout = 30,
        int page = 0,
        CancellationToken cancellationToken = default);

    Task<EventLogEntry?> GetByIdAsync(
        string connectionString,
        string tableName,
        int eventId,
        int commandTimeout = 30,
        CancellationToken cancellationToken = default);

    Task<bool> TestConnectionAsync(
        string connectionString,
        string tableName,
        CancellationToken cancellationToken = default);

    Task<DateTime?> GetLastAppStartTimeAsync(
        string connectionString,
        string tableName,
        int commandTimeout = 30,
        CancellationToken cancellationToken = default);
}
