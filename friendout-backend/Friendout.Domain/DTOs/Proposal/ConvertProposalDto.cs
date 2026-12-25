using System.Collections.Generic;
using Friendout.Domain.DTOs.SubActivity;

namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// What the organizer gives to turn a proposal into an activity. The date and time are always
/// needed. The description and the place only fill what the proposal does not have.
/// </summary>
public class ConvertProposalDto
{
    /// <summary>The chosen day, as picked in the availabilities.</summary>
    public DateOnly Date { get; set; }

    /// <summary>The start of the activity (UTC) on that day.</summary>
    public DateTime StartAt { get; set; }

    /// <summary>The description, required when the proposal has none.</summary>
    public string? Description { get; set; }

    /// <summary>Postal address of the place, when the proposal has no place.</summary>
    public string? Address { get; set; }

    /// <summary>Maps link of the place, when the proposal has no place.</summary>
    public string? MapLink { get; set; }

    /// <summary>Link of an online place, when the proposal has no place.</summary>
    public string? VirtualUrl { get; set; }

    /// <summary>Name of the online channel or room.</summary>
    public string? ChannelName { get; set; }

    /// <summary>Optional estimated price per person.</summary>
    public double? EstimatedPrice { get; set; }

    /// <summary>Optional cap on participants; never below the number of people registered at once.</summary>
    public int? MaxParticipants { get; set; }

    /// <summary>Equipment the participants need.</summary>
    public List<string> RequiredEquipmentNames { get; set; } = new();

    /// <summary>Optional steps of the activity, as on a regular activity.</summary>
    public List<CreateSubActivityDto> SubActivities { get; set; } = new();
}
