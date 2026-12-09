namespace Friendout.Domain.DTOs.Participant;

/// <summary>
/// The participants of an activity, split between the main activity and its sub-activities.
/// </summary>
public class UserActivityParticipantsDto
{
    /// <summary>The participants of the main activity.</summary>
    public List<ParticipantDto> MainActivityParticipants { get; set; } = [];

    /// <summary>The participants of the sub-activities (see <see cref="ParticipantDto.SubActivityId"/>).</summary>
    public List<ParticipantDto> SubActivityParticipants { get; set; } = [];
}
