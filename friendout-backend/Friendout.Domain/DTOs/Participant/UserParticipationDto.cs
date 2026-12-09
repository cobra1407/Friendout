using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Participant;

/// <summary>
/// The current user's participation in an activity or in one of its sub-activities.
/// </summary>
public class UserParticipationDto
{
    /// <summary>The activity identifier.</summary>
    [Required]
    public string ActivityId { get; set; }

    /// <summary>The sub-activity concerned, or <c>null</c> for the main activity.</summary>
    public string? SubActivityId { get; set; }

    /// <summary>The user's answer (participating, maybe, declined...).</summary>
    public ParticipationStatus Status { get; set; }
}
