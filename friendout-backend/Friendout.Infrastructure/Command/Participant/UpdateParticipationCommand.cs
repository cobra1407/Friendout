using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Enums;

namespace Friendout.Infrastructure.Command.Participant;

/// <summary>
/// Request to set the current user's participation in an activity.
/// </summary>
public class UpdateParticipationCommand
{
    /// <summary>The identifier of the activity to take part in.</summary>
    [Required]
    public string ActivityId { get; init; } = null!;

    /// <summary>The participation status chosen by the user.</summary>
    public ParticipationStatus Status { get; init; }

    /// <summary>The sub-activities the user takes part in, or <c>null</c> for the main activity only.</summary>
    public IReadOnlyList<string>? SubActivityIds  { get; init; }
}
