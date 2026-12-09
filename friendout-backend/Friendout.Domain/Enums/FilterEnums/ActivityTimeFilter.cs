namespace Friendout.Domain.Enums.FilterEnums;

/// <summary>
/// Restricts a list of activities to a time range.
/// </summary>
public enum ActivityTimeFilter
{
    /// <summary>All activities.</summary>
    All,

    /// <summary>Past activities.</summary>
    Past,

    /// <summary>Upcoming activities.</summary>
    Upcoming
}
