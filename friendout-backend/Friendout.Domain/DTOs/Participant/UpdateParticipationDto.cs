using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Participant;

/// <summary>
/// Request body to set the current user's participation in an activity.
/// </summary>
public class UpdateParticipationDto
{
    /// <summary>The sub-activities the user takes part in, or <c>null</c> for the main activity only.</summary>
    public List<string>? SubActivityIds  { get; set; }

    /// <summary>The participation status chosen by the user.</summary>
    public ParticipationStatus Status { get; set; }
}
