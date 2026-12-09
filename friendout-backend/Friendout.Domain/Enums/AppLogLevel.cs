namespace Friendout.Domain.Enums;

/// <summary>
/// Severity of an application log entry.
/// </summary>
public enum AppLogLevel
{
    /// <summary>A normal, informational event.</summary>
    Info,

    /// <summary>Something unexpected happened but the operation could continue.</summary>
    Warning,

    /// <summary>An operation failed.</summary>
    Error
}
