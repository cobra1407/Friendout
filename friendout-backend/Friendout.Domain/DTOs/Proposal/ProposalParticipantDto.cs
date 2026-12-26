namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// A user interested in a proposal.
/// </summary>
public class ProposalParticipantDto
{
    /// <summary>The display name of the user.</summary>
    public string Username { get; set; } = null!;

    /// <summary>The avatar URL of the user, if any.</summary>
    public string? AvatarUrl { get; set; }

    /// <summary>
    /// <c>true</c> once the user sent their availabilities (even an empty answer), <c>false</c>
    /// while they have only said they are interested.
    /// </summary>
    public bool HasSubmittedAvailability { get; set; }
}
