using Friendout.Domain.DTOs.Image;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// A proposal as shown to one given user: the idea, who is interested and that user's own answer.
/// The same shape serves the list and the details, which keeps the mapping in one place.
/// </summary>
public class ProposalDto
{
    /// <summary>The proposal identifier.</summary>
    public string Id { get; set; } = null!;

    /// <summary>The title of the proposed activity.</summary>
    public string Title { get; set; } = null!;

    /// <summary>The description of the proposed activity.</summary>
    public string Description { get; set; } = null!;

    /// <summary>First day (inclusive) on which people can say they are available.</summary>
    public DateOnly WindowStart { get; set; }

    /// <summary>Last day (inclusive) on which people can say they are available.</summary>
    public DateOnly WindowEnd { get; set; }

    /// <summary>Days of the window that the organizer ruled out: nobody can pick them.</summary>
    public List<DateOnly> ExcludedDays { get; set; } = new();

    /// <summary>Moment (UTC) after which participants can no longer answer (the organizer still can, for a while).</summary>
    public DateTime ResponseDeadline { get; set; }

    /// <summary>Where the proposal stands in its lifecycle.</summary>
    public ProposalStatus Status { get; set; }

    /// <summary>Optional external link (Komoot route, venue website...).</summary>
    public string? LinkUrl { get; set; }

    /// <summary>Optional place of the activity.</summary>
    public LocalisationDto? Localisation { get; set; }

    /// <summary>The pictures illustrating the idea, in display order; the first one is the cover.</summary>
    public List<ImageDto> Images { get; set; } = new();

    /// <summary>The display name of the organizer.</summary>
    public string? CreatedBy { get; set; }

    /// <summary><c>true</c> when the user this proposal is shown to is its organizer.</summary>
    public bool IsOrganizer { get; set; }

    /// <summary>The activity this proposal became, once <see cref="ProposalStatus.Converted"/>.</summary>
    public string? ConvertedActivityId { get; set; }

    /// <summary>How many users are interested (the organizer included).</summary>
    public int InterestedCount { get; set; }

    /// <summary>How many interested users already sent their availabilities.</summary>
    public int AnsweredCount { get; set; }

    /// <summary>The interested users.</summary>
    public List<ProposalParticipantDto> Participants { get; set; } = new();

    /// <summary>The user's own first answer: <c>true</c> interested, <c>false</c> declined, <c>null</c> not answered yet.</summary>
    public bool? MyInterest { get; set; }

    /// <summary>When the user sent their availabilities (UTC); <c>null</c> if they did not yet.</summary>
    public DateTime? MyAvailabilitySubmittedAt { get; set; }

    /// <summary>The days the user said they are available.</summary>
    public List<ProposalAvailabilityDayDto> MyAvailabilities { get; set; } = new();

    /// <summary>When the proposal was created (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>When the proposal was last changed (UTC).</summary>
    public DateTime UpdatedAt { get; set; }
}
