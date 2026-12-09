using Friendout.Domain.DTOs.Image;
using Friendout.Domain.DTOs.Localisation;

namespace Friendout.Domain.DTOs.Activity;

/// <summary>
/// Read-only view of an activity exposed via its public share link.
/// Intentionally excludes participant identities, comments, user equipment state,
/// and anything else not meant to be visible to an anonymous visitor. Participants
/// are exposed as counts only (see <see cref="ParticipantsCount"/>), never as a list
/// of names, since this page is reachable by anyone with the link.
/// </summary>
public class PublicActivityDto
{
    /// <summary>
    /// Real activity id. Not sensitive on its own (a non-enumerable GUID) — only used
    /// so an already-authenticated visitor can be redirected to the private detail page.
    /// </summary>
    public string ActivityId { get; set; } = null!;

    /// <summary>The activity title.</summary>
    public string Title { get; set; } = null!;

    /// <summary>The activity description.</summary>
    public string Description { get; set; } = null!;

    /// <summary>When the activity starts.</summary>
    public DateTime StartAt { get; set; }

    /// <summary>When the activity ends, if an end was set.</summary>
    public DateTime? EndAt { get; set; }

    /// <summary>The estimated price per person, if any.</summary>
    public double? EstimatedPrice { get; set; }

    /// <summary>The participant limit, if any.</summary>
    public int? MaxParticipants { get; set; }

    /// <summary>The cover image, if any.</summary>
    public ImageDto? Image { get; set; }

    /// <summary>Where the activity takes place, if specified.</summary>
    public LocalisationDto? Localisation { get; set; }

    /// <summary>
    /// Display name of the organizer only — no id, email, or other user data.
    /// Null if the activity is orphaned (its creator's account was deleted).
    /// </summary>
    public string? CreatedBy { get; set; }

    /// <summary>How many people answered each way (counts only, no identities).</summary>
    public PublicParticipantsCountDto ParticipantsCount { get; set; } = new();

    /// <summary>The sub-activities of the activity.</summary>
    public List<PublicSubActivityDto> SubActivities { get; set; } = [];

    /// <summary>The names of the equipment participants must bring.</summary>
    public List<string> RequiredEquipmentNames { get; set; } = [];
}

/// <summary>
/// Number of participants per answer, shown on the public page instead of a list of names.
/// </summary>
public class PublicParticipantsCountDto
{
    /// <summary>People who confirmed their participation.</summary>
    public int Participating { get; set; }

    /// <summary>People who answered "maybe".</summary>
    public int Maybe { get; set; }

    /// <summary>People who declined.</summary>
    public int NotParticipating { get; set; }
}

/// <summary>
/// A sub-activity as shown on the public page of an activity.
/// </summary>
public class PublicSubActivityDto
{
    /// <summary>The sub-activity name.</summary>
    public string Name { get; set; } = null!;

    /// <summary>When the sub-activity starts.</summary>
    public DateTime StartTime { get; set; }

    /// <summary>When the sub-activity ends.</summary>
    public DateTime EndTime { get; set; }

    /// <summary>The sub-activity description, if any.</summary>
    public string? Description { get; set; }

    /// <summary>The price per person, if any.</summary>
    public double? Price { get; set; }

    /// <summary>Where the sub-activity takes place, if different from the main activity.</summary>
    public LocalisationDto? Localisation { get; set; }
}
