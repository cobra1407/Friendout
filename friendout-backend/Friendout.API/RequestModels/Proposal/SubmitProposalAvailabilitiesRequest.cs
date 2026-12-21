using System.ComponentModel.DataAnnotations;
using Friendout.Domain.DTOs.Proposal;

namespace friendout_backend.RequestModels.Proposal;

/// <summary>
/// Request model to give the days the current user is available. It replaces any earlier answer.
/// </summary>
public class SubmitProposalAvailabilitiesRequest
{
    /// <summary>
    /// The days (and parts of days) the user is available. An empty list is a valid answer
    /// meaning "I can't make any of these days".
    /// </summary>
    [Required]
    public List<ProposalAvailabilityDayDto>? Days { get; set; }
}
