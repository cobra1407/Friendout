using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.Notification;

/// <summary>
/// An in-app notification addressed to a user.
/// </summary>
public class UserNotificationDto
{
    /// <summary>The notification identifier.</summary>
    public int Id { get; set; }

    /// <summary>The kind of notification; selects the template used to render it.</summary>
    public NotificationType Type { get; set; }

    /// <summary>
    /// JSON-serialized dictionary of template variables.
    /// The frontend uses these to render the notification in the user's locale.
    /// </summary>
    public string Payload { get; set; } = "{}";

    /// <summary>Whether the user has read the notification.</summary>
    public bool IsRead { get; set; }

    /// <summary>When the notification was created (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
