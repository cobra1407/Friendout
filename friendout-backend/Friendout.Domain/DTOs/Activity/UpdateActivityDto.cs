using Friendout.Domain.DTOs.SubActivity;
using Friendout.Domain.Models;

namespace Friendout.Domain.DTOs.Activity;

/// <summary>
/// Data to update an activity. The update replaces the whole activity: whatever is missing is erased.
/// </summary>
public class UpdateActivityDto : IActivityInput
{
    /// <summary>The identifier of the activity to update.</summary>
    public string Id { get; set; } = null!;

    /// <summary>The activity title.</summary>
    public string Title { get; set; } = null!;

    /// <summary>The activity description.</summary>
    public string Description { get; set; } = null!;

    /// <summary>When the activity starts.</summary>
    public DateTime StartAt { get; set; }

    /// <summary>When the activity ends.</summary>
    public DateTime EndAt { get; set; }

    /// <summary>The postal address, for an address location.</summary>
    public string? Address { get; set; }

    /// <summary>The map link, for a map location.</summary>
    public string? MapLink { get; set; }

    /// <summary>The invitation link, for an online location.</summary>
    public string? VirtualUrl { get; set; }

    /// <summary>The Discord channel name, for an online location.</summary>
    public string? ChannelName { get; set; }

    /// <summary>The estimated price per person, if any.</summary>
    public double? EstimatedPrice { get; set; }

    /// <summary>The participant limit, if any.</summary>
    public int? MaxParticipants { get; set; }

    /// <summary>The names of the equipment participants must bring.</summary>
    public List<string> RequiredEquipmentNames { get; set; } = new();

    /// <summary>The sub-activities of the activity.</summary>
    public List<CreateSubActivityDto> SubActivities { get; set; } = new();

    /// <summary>A new cover image to upload, if any.</summary>
    public FileUpload? ActivityImage { get; set; }

    /// <summary>Whether the current cover image must be removed.</summary>
    public bool RemoveImage { get; set; } = false;
}
