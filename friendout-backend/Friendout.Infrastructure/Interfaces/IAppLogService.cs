using System;
using System.Threading.Tasks;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Logs meaningful application events both to stdout (Docker) and to the database (admin panel).
/// Messages are stored as plain English strings
/// </summary>
public interface IAppLogService
{
    /// <summary>Records an informational event.</summary>
    /// <param name="category">The area of the application the event belongs to.</param>
    /// <param name="message">The message, as a plain English string.</param>
    Task LogInfoAsync(string category, string message);

    /// <summary>Records a warning: something unexpected happened but the operation could continue.</summary>
    /// <param name="category">The area of the application the event belongs to.</param>
    /// <param name="message">The message, as a plain English string.</param>
    Task LogWarningAsync(string category, string message);

    /// <summary>Records an error.</summary>
    /// <param name="category">The area of the application the event belongs to.</param>
    /// <param name="message">The message, as a plain English string.</param>
    /// <param name="ex">The exception that caused the error, if any.</param>
    Task LogErrorAsync(string category, string message, Exception? ex = null);
}
