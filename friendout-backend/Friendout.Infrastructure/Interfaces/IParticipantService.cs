using System.Threading.Tasks;
using Friendout.Domain.DTOs.Participant;
using Friendout.Infrastructure.Command.Participant;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Manages who takes part in an activity and in its sub-activities.
/// </summary>
public interface IParticipantService
{
    /// <summary>
    /// Gets the participants of an activity, split between the main activity and its sub-activities.
    /// </summary>
    /// <param name="activityId">The activity identifier.</param>
    /// <returns>The participants, or a failure if the activity does not exist.</returns>
    public Task<ServiceResult<UserActivityParticipantsDto>> GetActivityParticipantsAsync(string activityId);

    /// <summary>
    /// Saves a user's participation (status and chosen sub-activities) for an activity.
    /// Refused once the activity has started, or when a capped activity is full.
    /// </summary>
    /// <param name="command">The participation to save.</param>
    /// <param name="userId">The identifier of the participating user.</param>
    /// <returns>The user's resulting participation, or a failure if the activity or a sub-activity is invalid, the activity already started or it is full.</returns>
    public Task<ServiceResult<UserActivityParticipationDto>> SaveParticipationAsync(UpdateParticipationCommand command, string userId);
}
