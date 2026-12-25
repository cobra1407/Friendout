using System.ComponentModel.DataAnnotations;

namespace friendout_backend.RequestModels.Proposal;

/// <summary>
/// Request model to turn a proposal into an activity on a chosen date.
/// </summary>
public class ConvertProposalRequest
{
    /// <summary>The chosen day, as picked in the availabilities.</summary>
    [Required]
    public DateOnly? Date { get; set; }

    /// <summary>The start of the activity on that day, as an ISO 8601 date and time in UTC.</summary>
    [Required]
    public DateTime? StartAt { get; set; }
}
