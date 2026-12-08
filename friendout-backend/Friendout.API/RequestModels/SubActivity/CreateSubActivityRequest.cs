using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Constants;

namespace friendout_backend.RequestModels.SubActivity;

/// <summary>
/// A sub-activity of an activity (e.g. a hike followed by a restaurant), sent as part of
/// <see cref="friendout_backend.RequestModels.Activity.CreateActivityRequest.SubActivitiesJson"/>.
/// </summary>
public class CreateSubActivityRequest
{
    /// <summary>
    /// Identifier of an existing sub-activity, so it is updated instead of recreated when the
    /// activity is edited. Empty for a new sub-activity.
    /// </summary>
    [MaxLength(ValidationLimits.MaxNameLength)]
    public string? Id { get; set; }

    /// <summary>
    /// Name of the sub-activity.
    /// </summary>
    [Required, MaxLength(ValidationLimits.MaxNameLength)]
    public string Name { get; set; } = null!;

    /// <summary>
    /// Start time of day (e.g. "14:30"), applied to the date of the activity.
    /// </summary>
    [Required]
    public string StartTime { get; set; } = null!;

    /// <summary>
    /// End time of day (e.g. "16:00"), applied to the date of the activity. A sub-activity
    /// without an end time is ignored when the request is converted.
    /// </summary>
    public string? EndTime { get; set; }

    /// <summary>
    /// Optional description of the sub-activity.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Optional price of the sub-activity. Cannot be negative.
    /// </summary>
    public double? Price { get; set; }

    /// <summary>
    /// Physical address (optional). Only one of address, map link or virtual URL can be set;
    /// without any, the sub-activity uses the localisation of the activity.
    /// </summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? Address { get; set; }

    /// <summary>
    /// Map link (optional), subject to the same "only one localisation type" rule as the address.
    /// </summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? MapLink { get; set; }

    /// <summary>
    /// Virtual URL for an online sub-activity (optional), subject to the same "only one
    /// localisation type" rule as the address.
    /// </summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? VirtualUrl { get; set; }

    /// <summary>
    /// Optional room/channel name shown instead of the raw virtual URL (e.g. "#Activity").
    /// Virtual only.
    /// </summary>
    [MaxLength(ValidationLimits.MaxChannelNameLength)]
    public string? VirtualChannelName { get; set; }
}
