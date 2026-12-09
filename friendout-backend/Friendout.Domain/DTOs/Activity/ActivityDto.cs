using Friendout.Domain.DTOs.Image;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.DTOs.SubActivity;

/// <summary>
/// An activity as shown in lists.
/// </summary>
public class ActivityDto
{
    /// <summary>The activity identifier.</summary>
    public string Id { get; set; } = null!;

    /// <summary>The activity title.</summary>
    public string Title { get; set; } = null!;

    /// <summary>The activity description.</summary>
    public string Description { get; set; } = null!;

    /// <summary>When the activity starts.</summary>
    public DateTime StartAt { get; set; }

    /// <summary>When the activity ends, if an end was set.</summary>
    public DateTime? EndAt { get; set; }

    /// <summary>The sub-activities of the activity.</summary>
    public List<SubActivityDto>? SubActivities { get; set; }

    /// <summary>Where the activity takes place, if specified.</summary>
    public LocalisationDto? Localisation{ get; set; }

    /// <summary>The estimated price per person, if any.</summary>
    public double? EstimatedPrice { get; set; }

    /// <summary>The participant limit, if any.</summary>
    public int? MaxParticipants { get; set; }

    /// <summary>The cover image, if any.</summary>
    public ImageDto? Image { get; set; }

    /// <summary>The display name of the organizer; <c>null</c> if the creator's account was deleted.</summary>
    public string? CreatedBy { get; set; }

    /// <summary>The number of participants, whatever their status.</summary>
    public int NbParticipants { get; set; }

    /// <summary>
    /// Main-activity participants with status Participating. This is the number that counts
    /// toward <see cref="MaxParticipants"/> (NbParticipants counts every status).
    /// </summary>
    public int NbConfirmedParticipants { get; set; }

    /// <summary>Whether the activity requires any equipment.</summary>
    public bool HasEquipment { get; set; }

    /// <summary>When the activity was created (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>When the activity was last updated (UTC).</summary>
    public DateTime UpdatedAt { get; set; }
}
