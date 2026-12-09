using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Participant;

/// <summary>
/// A person taking part in an activity or in one of its sub-activities.
/// </summary>
public class ParticipantDto
{
    /// <summary>The identifier of the participation record.</summary>
    public required string ParticipationId { get; set; }

    /// <summary>The display name of the participant.</summary>
    public required string Username { get; set; }

    /// <summary>The avatar URL of the participant, if any.</summary>
    public string? AvatarUrl { get; set; }

    /// <summary>The sub-activity concerned, or <c>null</c> for the main activity.</summary>
    public string? SubActivityId { get; set; }

    /// <summary>The participant's answer (participating, maybe, declined...).</summary>
    public ParticipationStatus ParticipationStatus { get; set; }
}
