namespace Friendout.Domain.DTOs.User;

/// <summary>
/// Minimal public information about a user.
/// </summary>
public class UserDto
{
    /// <summary>The user identifier.</summary>
    public string UserId { get; set; }

    /// <summary>The display name.</summary>
    public string Name { get; set; }

    /// <summary>The avatar URL.</summary>
    public string AvatarUrl { get; set; }
}
