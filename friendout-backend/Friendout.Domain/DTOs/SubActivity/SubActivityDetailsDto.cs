using Friendout.Domain.DTOs.Participant;
using Friendout.Domain.DTOs.Localisation;

namespace Friendout.Domain.DTOs.SubActivity;

/// <summary>
/// A sub-activity in full, with its participants, as shown on the activity detail page.
/// </summary>
public class SubActivityDetailsDto
{
    /// <summary>The sub-activity identifier.</summary>
    public string Id { get; set; } = null!;

    /// <summary>The sub-activity name.</summary>
    public string Name { get; set; } = null!;

    /// <summary>When the sub-activity starts.</summary>
    public DateTime StartTime { get; set; }

    /// <summary>The sub-activity description, if any.</summary>
    public string? Description { get; set; }

    /// <summary>When the sub-activity ends.</summary>
    public DateTime EndTime { get; set; }

    /// <summary>The price per person, if any.</summary>
    public double? Price { get; set; }

    /// <summary>Where the sub-activity takes place, if different from the main activity.</summary>
    public LocalisationDto? Localisation { get; set; }

    /// <summary>The people taking part in the sub-activity.</summary>
    public List<ParticipantDto>? Participants { get; set; }
}
