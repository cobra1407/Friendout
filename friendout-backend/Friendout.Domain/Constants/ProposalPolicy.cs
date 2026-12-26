namespace Friendout.Domain.Constants;

/// <summary>
/// The time rules of a proposal's life, in one place. A proposal never lives forever: it stops
/// taking answers at its deadline, its organizer then has a grace period to confirm a date, and a
/// proposal left alone expires and is eventually deleted.
/// </summary>
public static class ProposalPolicy
{
    /// <summary>Days after creation at which answers stop, when the organizer gives no deadline.</summary>
    public const int DefaultResponseDeadlineDays = 14;

    /// <summary>Furthest the organizer can push the deadline, in days after creation.</summary>
    public const int MaxResponseDeadlineDays = 30;

    /// <summary>
    /// Days after the deadline during which the organizer can still confirm a date. Once over, an
    /// open proposal expires.
    /// </summary>
    public const int OrganizerGraceDays = 7;

    /// <summary>Days an expired proposal is kept before it is deleted with its images.</summary>
    public const int ExpiredRetentionDays = 30;

    /// <summary>
    /// The last day a response deadline can fall on: the day before the window starts, or today
    /// when that day is already over.
    /// </summary>
    /// <param name="nowUtc">The current moment (UTC).</param>
    /// <param name="windowStart">The first day of the proposal's window.</param>
    /// <returns>The day.</returns>
    public static DateOnly LatestResponseDeadlineDay(DateTime nowUtc, DateOnly windowStart)
    {
        var dayBeforeStart = windowStart.AddDays(-1);
        var today = DateOnly.FromDateTime(nowUtc);
        return dayBeforeStart > today ? dayBeforeStart : today;
    }

    /// <summary>
    /// The deadline given to a proposal created without one: the end of the day before the window
    /// starts, so a date can still be confirmed. A window starting today closes tonight. It is at
    /// most <see cref="DefaultResponseDeadlineDays"/> days from now, and never after the last day of
    /// the window.
    /// </summary>
    /// <param name="nowUtc">The moment of creation (UTC).</param>
    /// <param name="windowStart">The first day of the proposal's window.</param>
    /// <param name="windowEnd">The last day of the proposal's window.</param>
    /// <returns>The deadline (UTC).</returns>
    public static DateTime DefaultResponseDeadline(DateTime nowUtc, DateOnly windowStart, DateOnly windowEnd)
    {
        var standard = nowUtc.AddDays(DefaultResponseDeadlineDays);
        var target = LatestResponseDeadlineDay(nowUtc, windowStart)
            .ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);
        if (standard < target)
            target = standard;
        // 23:59:59 rather than the very last tick: the database rounds datetime(3) values.
        var endOfWindow = windowEnd.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);
        return target < endOfWindow ? target : endOfWindow;
    }
}
