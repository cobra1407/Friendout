using Friendout.Domain.Enums.FilterEnums;

namespace friendout_backend.RequestModels.Filters;

/// <summary>
/// Query parameters used to filter and page the list of activities.
/// </summary>
public class ActivityFilter
{
    /// <summary>
    /// Restricts the list to upcoming, past or all activities. Defaults to all.
    /// </summary>
    public ActivityTimeFilter TimeFilter { get; set; } = ActivityTimeFilter.All;

    /// <summary>
    /// When true, only the activities of the current user are returned.
    /// </summary>
    public bool OnlyOwnActivity { get; set; } = false;

    /// <summary>
    /// Keyword searched in the title or the description of the activities.
    /// </summary>
    public string? Search { get; set; }

    /// <summary>
    /// Number of activities to skip (used for infinite scrolling).
    /// </summary>
    public int Skip { get; set; } = 0;

    /// <summary>
    /// Maximum number of activities to return in one page. Defaults to 20.
    /// </summary>
    public int Take { get; set; } = 20;

}