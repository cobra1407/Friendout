using System;
using System.Collections.Generic;
using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// One of the best dates found for a proposal, with who could come. Only shown to the organizer.
/// </summary>
public class ProposalDateSuggestionDto
{
    /// <summary>The suggested day.</summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// The part(s) of the day that suit the most people. <see cref="DayPart.WholeDay"/> when the
    /// whole day works for everyone counted; otherwise the slot to aim for (for example an evening).
    /// </summary>
    public DayPart DayParts { get; set; }

    /// <summary>How many interested people are available on this slot, the organizer included.</summary>
    public int AvailableCount { get; set; }

    /// <summary>How many people are interested in the proposal.</summary>
    public int InterestedCount { get; set; }

    /// <summary>Names of the people available on this slot.</summary>
    public List<string> AvailableUsernames { get; set; } = new();

    /// <summary>Names of the people who answered but cannot come on this slot.</summary>
    public List<string> UnavailableUsernames { get; set; } = new();

    /// <summary>Names of the interested people who have not given their availabilities yet.</summary>
    public List<string> PendingUsernames { get; set; } = new();
}
