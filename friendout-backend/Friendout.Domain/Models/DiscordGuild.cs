using System.Text.Json.Serialization;

namespace Friendout.Domain.Models;

/// <summary>
/// A Discord server (guild) as returned by the Discord API during OAuth login.
/// Used to check whether the user belongs to an allowed guild.
/// </summary>
public class DiscordGuild
{
    /// <summary>The guild identifier.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    /// <summary>The guild name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The hash of the guild icon.</summary>
    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    /// <summary>The hash of the guild banner.</summary>
    [JsonPropertyName("banner")]
    public string? Banner { get; set; }

    /// <summary>Whether the user owns the guild.</summary>
    [JsonPropertyName("owner")]
    public bool? Owner { get; set; }

    /// <summary>The user's permissions in the guild, as a bit set.</summary>
    [JsonPropertyName("permissions")]
    public long? Permissions { get; set; }

    /// <summary>The user's permissions in the guild, as a string (supports values beyond 64 bits).</summary>
    [JsonPropertyName("permissions_new")]
    public string? PermissionsNew { get; set; }

    /// <summary>The features enabled on the guild.</summary>
    [JsonPropertyName("features")]
    public List<string>? Features { get; set; }
}