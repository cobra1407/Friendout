using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using friendout_backend.RequestModels.SubActivity;
using Friendout.Domain.Constants;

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

    /// <summary>The description, required when the proposal has none.</summary>
    public string? Description { get; set; }

    /// <summary>Postal address, when the proposal has no place.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? Address { get; set; }

    /// <summary>Maps link, when the proposal has no place.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? MapLink { get; set; }

    /// <summary>Link of an online place, when the proposal has no place.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? VirtualUrl { get; set; }

    /// <summary>Name of the online channel or room.</summary>
    [MaxLength(ValidationLimits.MaxChannelNameLength)]
    public string? ChannelName { get; set; }

    /// <summary>Optional estimated price per person.</summary>
    public double? EstimatedPrice { get; set; }

    /// <summary>Optional cap on participants.</summary>
    public int? MaxParticipants { get; set; }

    /// <summary>Equipment the participants need.</summary>
    public List<string>? RequiredEquipmentNames { get; set; }

    /// <summary>Optional steps of the activity.</summary>
    public List<CreateSubActivityRequest>? SubActivities { get; set; }
}
