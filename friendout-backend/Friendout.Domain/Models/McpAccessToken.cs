using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Friendout.Domain.Enums;

namespace Friendout.Domain.Models;

/// <summary>
/// Personal access token that lets an AI client act on behalf of a user through the MCP server.
/// The raw token is shown once at creation and never stored: only its hash is kept.
/// </summary>
[Table("mcp_access_tokens")]
public class McpAccessToken
{
    [Key]
    [Column("id")]
    [MaxLength(191)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>The user this token acts for.</summary>
    [Required]
    [Column("user_id")]
    [MaxLength(191)]
    public string UserId { get; set; } = null!;
    public User User { get; set; } = null!;

    /// <summary>Label chosen by the user to recognise the client, e.g. "Claude Code laptop".</summary>
    [Required]
    [Column("name")]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    /// <summary>SHA-256 hash (hex) of the raw token.</summary>
    [Required]
    [Column("token_hash")]
    [MaxLength(64)]
    public string TokenHash { get; set; } = null!;

    [Column("scopes")]
    public McpTokenScopes Scopes { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("last_used_at")]
    public DateTime? LastUsedAt { get; set; }

    /// <summary>Null while the token has not been revoked.</summary>
    [Column("revoked_at")]
    public DateTime? RevokedAt { get; set; }
}
