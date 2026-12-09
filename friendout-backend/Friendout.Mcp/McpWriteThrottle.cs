using System.Threading.RateLimiting;
using ModelContextProtocol;

namespace Friendout.Mcp;

/// <summary>
/// Caps how many write calls (create, update, join) one user can make through MCP.
///
/// The IP-based limiter of the web API runs before authentication, so it cannot tell users
/// apart. This one runs inside the tools, after authentication, and is keyed on the user id:
/// a stolen token cannot flood the app with activities, and creating several tokens does not
/// multiply the quota.
/// </summary>
public sealed class McpWriteThrottle : IDisposable
{
    /// <summary>Default number of writes allowed per user over any one-minute window.</summary>
    public const int DefaultPerMinute = 10;
    /// <summary>Default number of writes allowed per user over any one-hour window.</summary>
    public const int DefaultPerHour = 60;

    private readonly PartitionedRateLimiter<string> _limiter;

    /// <summary>
    /// Initializes a new instance of the <see cref="McpWriteThrottle"/> class.
    /// </summary>
    /// <param name="perMinute">Writes allowed per user and per minute.</param>
    /// <param name="perHour">Writes allowed per user and per hour.</param>
    public McpWriteThrottle(int perMinute = DefaultPerMinute, int perHour = DefaultPerHour)
    {
        // Chained: a call must fit in both windows. The short one stops bursts,
        // the long one stops a slow but steady flood.
        _limiter = PartitionedRateLimiter.CreateChained(
            CreateLimiter(perMinute, TimeSpan.FromMinutes(1), segments: 6),
            CreateLimiter(perHour, TimeSpan.FromHours(1), segments: 12));
    }

    /// <summary>Counts one write for this user, or throws if the quota is used up.</summary>
    /// <param name="userId">The identifier of the user making the write.</param>
    /// <exception cref="ModelContextProtocol.McpException">The user exceeded the allowed number of writes.</exception>
    public void EnsureAllowed(string userId)
    {
        using var lease = _limiter.AttemptAcquire(userId);
        if (!lease.IsAcquired)
            throw new McpException("Too many changes in a short time. Wait a few minutes before trying again.");
    }

    private static PartitionedRateLimiter<string> CreateLimiter(int permitLimit, TimeSpan window, int segments)
        => PartitionedRateLimiter.Create<string, string>(userId =>
            RateLimitPartition.GetSlidingWindowLimiter(userId, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                SegmentsPerWindow = segments,
                QueueLimit = 0
            }));

    /// <inheritdoc />
    public void Dispose() => _limiter.Dispose();
}
