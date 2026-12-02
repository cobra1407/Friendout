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
    public const int DefaultPerMinute = 10;
    public const int DefaultPerHour = 60;

    private readonly PartitionedRateLimiter<string> _limiter;

    public McpWriteThrottle(int perMinute = DefaultPerMinute, int perHour = DefaultPerHour)
    {
        // Chained: a call must fit in both windows. The short one stops bursts,
        // the long one stops a slow but steady flood.
        _limiter = PartitionedRateLimiter.CreateChained(
            CreateLimiter(perMinute, TimeSpan.FromMinutes(1), segments: 6),
            CreateLimiter(perHour, TimeSpan.FromHours(1), segments: 12));
    }

    /// <summary>Counts one write for this user, or throws if the quota is used up.</summary>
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

    public void Dispose() => _limiter.Dispose();
}
