namespace Friendout.Domain.DTOs.Participant;

/// <summary>
/// The result of saving a user's participation: their own participations and the updated participant lists.
/// </summary>
public class UserActivityParticipationDto
{
    /// <summary>The user's participation in the main activity.</summary>
    public UserParticipationDto? UserMainParticipation { get; set; }

    /// <summary>The user's participations in the sub-activities.</summary>
    public List<UserParticipationDto> UserSubActivitiesParticipations { get; set; } = [];

    /// <summary>The participants of the main activity.</summary>
    public List<ParticipantDto> MainActivityParticipants { get; set; }

    /// <summary>The participants of the sub-activities.</summary>
    public List<ParticipantDto> SubActivitiesParticipants { get; set; }
}
