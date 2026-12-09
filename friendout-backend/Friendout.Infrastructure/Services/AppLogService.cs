using System;
using System.Threading.Tasks;
using Friendout.Domain.Context;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Interfaces;
using Microsoft.Extensions.Logging;

namespace Friendout.Infrastructure.Services;

/// <summary>
/// Default implementation of <see cref="IAppLogService"/>: writes each entry to the logger and to the database.
/// </summary>
public class AppLogService : IAppLogService
{
    private readonly FriendoutDbContext _db;
    private readonly ILogger<AppLogService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppLogService"/> class.
    /// </summary>
    /// <param name="db">The database context.</param>
    /// <param name="logger">The logger.</param>
    public AppLogService(FriendoutDbContext db, ILogger<AppLogService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task LogInfoAsync(string category, string message)
        => WriteAsync(AppLogLevel.Info, category, message, null);

    /// <inheritdoc />
    public Task LogWarningAsync(string category, string message)
        => WriteAsync(AppLogLevel.Warning, category, message, null);

    /// <inheritdoc />
    public Task LogErrorAsync(string category, string message, Exception? ex = null)
        => WriteAsync(AppLogLevel.Error, category, message, ex);

    private async Task WriteAsync(AppLogLevel level, string category, string message, Exception? ex)
    {
        var logLevel = level switch
        {
            AppLogLevel.Warning => LogLevel.Warning,
            AppLogLevel.Error   => LogLevel.Error,
            _                   => LogLevel.Information
        };
        _logger.Log(logLevel, ex, "[{Category}] {Message}", category, message);

        _db.AppLogs.Add(new AppLog
        {
            Level     = level,
            Category  = category,
            Message   = message,
            Exception = ex?.ToString(),
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (Exception saveEx)
        {
            _logger.LogWarning(saveEx, "AppLogService: failed to persist log to database.");
        }
    }
}
