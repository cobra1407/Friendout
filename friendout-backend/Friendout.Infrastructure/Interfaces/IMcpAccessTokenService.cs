using System.Collections.Generic;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.McpToken;
using Friendout.Domain.Enums;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

public interface IMcpAccessTokenService
{
    /// <summary>
    /// Creates a token. <paramref name="lifetimeDays"/> defaults to 90 and cannot exceed 365.
    /// </summary>
    Task<ServiceResult<CreatedMcpAccessTokenDto>> CreateAsync(
        string userId, string name, McpTokenScopes scopes, int? lifetimeDays = null);

    /// <summary>Tokens of the user that are not revoked, newest first (expired ones included).</summary>
    Task<ServiceResult<List<McpAccessTokenDto>>> ListAsync(string userId);

    /// <summary>Revokes one of the user's own tokens.</summary>
    Task<ServiceResult<bool>> RevokeAsync(string userId, string tokenId);

    /// <summary>Returns who the token acts for, or null when it must be refused.</summary>
    Task<McpTokenIdentity?> ValidateAsync(string rawToken);
}
