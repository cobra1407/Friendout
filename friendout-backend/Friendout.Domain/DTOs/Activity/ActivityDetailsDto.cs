using Friendout.Domain.DTOs.Comment;
using Friendout.Domain.DTOs.Equipment;
using Friendout.Domain.DTOs.Image;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.DTOs.Participant;
using Friendout.Domain.DTOs.SubActivity;

namespace Friendout.Domain.DTOs.Activity;

/// <summary>
/// An activity in full, as shown on its detail page: participants, equipment, sub-activities and comments.
/// </summary>
public class ActivityDetailsDto
{
    // === Activity core ===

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

    /// <summary>The estimated price per person for the main activity, if any.</summary>
    public double? EstimatedPrice { get; set; }

    /// <summary>The total price per person, including sub-activities.</summary>
    public double TotalPrice { get; set; }

    /// <summary>The participant limit, if any.</summary>
    public int? MaxParticipants { get; set; }

    /// <summary>The cover image, if any.</summary>
    public ImageDto? Image { get; set; }

    /// <summary>Where the activity takes place, if specified.</summary>
    public LocalisationDto? Localisation { get; set; }

    // === Meta ===

    /// <summary>The display name of the organizer; <c>null</c> if the creator's account was deleted.</summary>
    public string? CreatedBy { get; set; }

    /// <summary>When the activity was created (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>When the activity was last updated (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    // === Public sharing ===

    /// <summary>The token of the public share link, or <c>null</c> if no link was generated yet.</summary>
    public string? ShareToken { get; set; }

    // === User MainActivity Participation ===

    /// <summary>The current user's participation in the main activity, if any.</summary>
    public UserParticipationDto? UserMainParticipation { get; set; }

    // === User SubActivity Participations

    /// <summary>The current user's participation in each sub-activity.</summary>
    public List<UserParticipationDto> UserSubActivitiesParticipations { get; set; } = [];

    // === Participants (main activity) ===

    /// <summary>The participants of the main activity.</summary>
    public List<ParticipantDto> Participants { get; set; } = [];

    // === Equipments ===

    /// <summary>The equipment required for the activity.</summary>
    public List<EquipmentDto> RequiredEquipments { get; set; } = [];

    // === User Equipements ===

    /// <summary>The current user's state for each required equipment (e.g. already packed).</summary>
    public List<UserEquipmentDto> UserEquipments { get; set; } = [];

    // === Sub activities ===

    /// <summary>The sub-activities, with their details.</summary>
    public List<SubActivityDetailsDto> SubActivities { get; set; } = [];

    // === Comments ===

    /// <summary>The comments posted under the activity.</summary>
    public List<CommentDto> Comments { get; set; } = [];
}
