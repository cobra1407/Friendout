using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// One day on which a user says they are available.
/// </summary>
public class ProposalAvailabilityDayDto
{
    /// <summary>The day (no time, no time zone).</summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// The parts of the day the user is available. <see cref="DayPart.WholeDay"/> by default;
    /// a subset when the user restricted their answer.
    /// </summary>
    public DayPart DayParts { get; set; } = DayPart.WholeDay;
}
