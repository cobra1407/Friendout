using System.ComponentModel.DataAnnotations;

namespace friendout_backend.RequestModels.Proposal;

/// <summary>
/// Request model to say whether the current user is interested in a proposal.
/// </summary>
public class SetProposalInterestRequest
{
    /// <summary><c>true</c> to take part, <c>false</c> to decline. The organizer cannot decline.</summary>
    [Required]
    public bool? IsInterested { get; set; }
}
