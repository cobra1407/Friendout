using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Constants;

namespace Friendout.Domain.DTOs.SubActivity;

/// <summary>
/// Data to create (or, when <see cref="Id"/> is set, to keep and update) a sub-activity.
/// </summary>
public class CreateSubActivityDto
{
    /// <summary>The identifier of an existing sub-activity to update; <c>null</c> for a new one.</summary>
    [MaxLength(ValidationLimits.MaxNameLength)]
    public string? Id { get; set; }

    /// <summary>The sub-activity name.</summary>
    [Required, MaxLength(ValidationLimits.MaxNameLength)]
    public string Name { get; set; } = null!;

    /// <summary>When the sub-activity starts.</summary>
    [Required]
    public DateTime StartTime { get; set; }

    /// <summary>When the sub-activity ends; must be after the start.</summary>
    [Required]
    public DateTime EndTime { get; set; }

    /// <summary>An optional description.</summary>
    public string? Description { get; set; }

    /// <summary>The price per person, if any.</summary>
    public double? Price { get; set; }

    /// <summary>The postal address, if the place differs from the main activity.</summary>
    public string? Address { get; set; }

    /// <summary>The map link, if the place differs from the main activity.</summary>
    public string? MapLink { get; set; }

    /// <summary>The invitation link, for an online sub-activity.</summary>
    public string? VirtualUrl { get; set; }

    /// <summary>The Discord channel name, for an online sub-activity.</summary>
    public string? ChannelName { get; set; }
}
