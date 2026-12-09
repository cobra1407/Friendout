namespace Friendout.Domain.DTOs.Image;

/// <summary>
/// An image attached to an activity.
/// </summary>
public class ImageDto
{
    /// <summary>The image identifier.</summary>
    public string Id { get; set; }

    /// <summary>The URL where the image can be loaded.</summary>
    public string Url { get; set; }

    /// <summary>An alternative text describing the image, if any.</summary>
    public string? AltText { get; set; }
}
