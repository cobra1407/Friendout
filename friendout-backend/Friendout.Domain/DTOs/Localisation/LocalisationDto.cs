using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Localisation;

/// <summary>
/// Where an activity or a sub-activity takes place.
/// </summary>
public class LocalisationDto
{
    /// <summary>The kind of place; tells which of the other fields is filled.</summary>
    public LocalisationType Type { get; set; }

    /// <summary>The postal address, for <see cref="LocalisationType.Address"/>.</summary>
    public string? Address { get; set; }

    /// <summary>The map link, for <see cref="LocalisationType.MapLink"/>.</summary>
    public string? MapLink { get; set; }

    /// <summary>The invitation link, for <see cref="LocalisationType.Virtual"/>.</summary>
    public string? VirtualUrl { get; set; }

    /// <summary>The Discord channel name, for <see cref="LocalisationType.Virtual"/>.</summary>
    public string? ChannelName { get; set; }

    /// <summary>A human-readable name of the place, ready to display.</summary>
    public string? DisplayName { get; set; }
}
