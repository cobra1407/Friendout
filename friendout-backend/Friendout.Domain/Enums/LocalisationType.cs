namespace Friendout.Domain.Enums;

/// <summary>
/// The kind of place where an activity happens.
/// </summary>
public enum LocalisationType
{
    /// <summary>A postal address.</summary>
    Address,

    /// <summary>A link to a map (e.g. Google Maps).</summary>
    MapLink,

    /// <summary>An online meeting, described by an invitation link or a Discord channel.</summary>
    Virtual
}
