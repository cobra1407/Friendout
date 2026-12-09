using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.OAuth;

/// <summary>
/// The user information returned by an OAuth provider after a successful login.
/// </summary>
public class OAuthUserData
{
    /// <summary>The provider the user logged in with.</summary>
    public required ProviderEnum Provider { get; init; }

    /// <summary>The user's identifier on that provider.</summary>
    public required string ProviderUserId { get; init; }

    /// <summary>The display name on that provider.</summary>
    public required string Username { get; init; }

    /// <summary>The email address, if the provider shared one.</summary>
    public string? Email { get; init; }

    /// <summary>The avatar URL, if the provider shared one.</summary>
    public string? AvatarUrl { get; init; }
}
