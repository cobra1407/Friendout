using System.Collections.Generic;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.McpToken;
using Friendout.Domain.Enums;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Manages the personal access tokens that let an MCP client act on behalf of a user.
/// </summary>
public interface IMcpAccessTokenService
{
    /// <summary>
    /// Creates a token. <paramref name="lifetimeDays"/> defaults to 90 and cannot exceed 365.
    /// </summary>
    /// <param name="userId">The identifier of the user the token acts for.</param>
    /// <param name="name">A label chosen by the user to recognise the token.</param>
    /// <param name="scopes">The permissions granted to the token.</param>
    /// <param name="lifetimeDays">The validity in days, or <c>null</c> for the default.</param>
    /// <returns>The created token, including its raw value (only shown once), or a failure.</returns>
    Task<ServiceResult<CreatedMcpAccessTokenDto>> CreateAsync(
        string userId, string name, McpTokenScopes scopes, int? lifetimeDays = null);

    /// <summary>Tokens of the user that are not revoked, newest first (expired ones included).</summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The user's tokens.</returns>
    Task<ServiceResult<List<McpAccessTokenDto>>> ListAsync(string userId);

    /// <summary>Revokes one of the user's own tokens.</summary>
    /// <param name="userId">The user identifier (must own the token).</param>
    /// <param name="tokenId">The token identifier.</param>
    /// <returns><c>true</c> if the token was revoked, or a failure if it does not exist.</returns>
    Task<ServiceResult<bool>> RevokeAsync(string userId, string tokenId);

    /// <summary>Returns who the token acts for, or null when it must be refused.</summary>
    /// <param name="rawToken">The token value presented by the client.</param>
    /// <returns>The identity and scopes behind the token, or <c>null</c> if it is unknown, expired or revoked.</returns>
    Task<McpTokenIdentity?> ValidateAsync(string rawToken);
}
