using Friendout.Domain.Enums;

namespace Friendout.Domain.DTOs.McpToken;

/// <summary>What can be shown about an existing token. Never contains the token or its hash.</summary>
public record McpAccessTokenDto(
    string Id,
    string Name,
    McpTokenScopes Scopes,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? LastUsedAt);

/// <summary>Result of a creation: the only time the raw token is available.</summary>
public record CreatedMcpAccessTokenDto(string RawToken, McpAccessTokenDto Token);

/// <summary>Identity carried by a valid token.</summary>
public record McpTokenIdentity(string UserId, McpTokenScopes Scopes);
