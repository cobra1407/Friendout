namespace Friendout.Domain.Enums;

/// <summary>
/// The parts of a day a user can be available for, combined as flags. A user who is free all day
/// is stored as <see cref="WholeDay"/>; a restricted answer (e.g. "evening only") is a subset.
/// </summary>
[Flags]
public enum DayPart
{
    /// <summary>No part of the day. Never stored: a day without any part is simply not available.</summary>
    None = 0,

    /// <summary>The morning.</summary>
    Morning = 1,

    /// <summary>The afternoon.</summary>
    Afternoon = 2,

    /// <summary>The evening.</summary>
    Evening = 4,

    /// <summary>The whole day: the default answer when a user marks a day as available.</summary>
    WholeDay = Morning | Afternoon | Evening
}
