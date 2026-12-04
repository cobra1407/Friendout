using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.McpToken;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Friendout.Infrastructure.Services;

/// <summary>
/// Creation, listing, revocation and validation of MCP access tokens.
///
/// Security design:
/// - Tokens are 256-bit random values, shown once.
/// - Only their SHA-256 hash is stored: a database leak does not reveal usable tokens.
///   A fast hash is enough here because a 256-bit random value cannot be guessed
///   (unlike a password, which would need a slow hash).
/// </summary>
public class McpAccessTokenService : IMcpAccessTokenService
{
    public const string TokenPrefix = "mcp_";
    public const int MaxActiveTokensPerUser = 5;
    public const int DefaultLifetimeDays = 90;
    public const int MaxLifetimeDays = 365;
    private const int MaxNameLength = 100;

    // Avoids one database write per MCP call just to track usage.
    private static readonly TimeSpan LastUsedPrecision = TimeSpan.FromMinutes(1);

    private readonly FriendoutDbContext _db;

    public McpAccessTokenService(FriendoutDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<CreatedMcpAccessTokenDto>> CreateAsync(
        string userId, string name, McpTokenScopes scopes, int? lifetimeDays = null)
    {
        var trimmedName = name?.Trim();
        if (string.IsNullOrEmpty(trimmedName) || trimmedName.Length > MaxNameLength)
            return ServiceResult<CreatedMcpAccessTokenDto>.Failure("invalid_name");

        // At least one scope, and no unknown bit.
        if (scopes == McpTokenScopes.None || (scopes & ~McpTokenScopes.All) != 0)
            return ServiceResult<CreatedMcpAccessTokenDto>.Failure("invalid_scopes");

        var days = lifetimeDays ?? DefaultLifetimeDays;
        if (days < 1 || days > MaxLifetimeDays)
            return ServiceResult<CreatedMcpAccessTokenDto>.Failure("invalid_lifetime");

        var user = await _db.Users.FindAsync(userId);
        if (user is null || user.DeletionScheduledAt is not null)
            return ServiceResult<CreatedMcpAccessTokenDto>.Failure("user_not_allowed");

        var now = DateTime.UtcNow;
        var activeCount = await _db.McpAccessTokens.CountAsync(t =>
            t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now);
        if (activeCount >= MaxActiveTokensPerUser)
            return ServiceResult<CreatedMcpAccessTokenDto>.Failure("token_limit_reached");

        var rawToken = GenerateRawToken();
        var token = new McpAccessToken
        {
            UserId = userId,
            Name = trimmedName,
            TokenHash = HashToken(rawToken),
            Scopes = scopes,
            CreatedAt = now,
            ExpiresAt = now.AddDays(days)
        };

        _db.McpAccessTokens.Add(token);
        await _db.SaveChangesAsync();

        return ServiceResult<CreatedMcpAccessTokenDto>.Success(
            new CreatedMcpAccessTokenDto(rawToken, ToDto(token)));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<List<McpAccessTokenDto>>> ListAsync(string userId)
    {
        var tokens = await _db.McpAccessTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return ServiceResult<List<McpAccessTokenDto>>.Success(tokens.Select(ToDto).ToList());
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> RevokeAsync(string userId, string tokenId)
    {
        // Filtering on the owner too: knowing an id must not allow revoking someone else's token.
        var token = await _db.McpAccessTokens
            .FirstOrDefaultAsync(t => t.Id == tokenId && t.UserId == userId);

        if (token is null)
            return ServiceResult<bool>.Failure("not_found");

        token.RevokedAt ??= DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ServiceResult<bool>.Success(true);
    }

    /// <inheritdoc />
    public async Task<McpTokenIdentity?> ValidateAsync(string rawToken)
    {
        if (string.IsNullOrEmpty(rawToken) || !rawToken.StartsWith(TokenPrefix, StringComparison.Ordinal))
            return null;

        var hash = HashToken(rawToken);
        var token = await _db.McpAccessTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        var now = DateTime.UtcNow;
        if (token is null || token.RevokedAt is not null || token.ExpiresAt <= now)
            return null;

        // Refused while the account is pending deletion; works again if the deletion is cancelled.
        if (token.User.DeletionScheduledAt is not null)
            return null;

        if (token.LastUsedAt is null || now - token.LastUsedAt >= LastUsedPrecision)
        {
            token.LastUsedAt = now;
            await _db.SaveChangesAsync();
        }

        return new McpTokenIdentity(token.UserId, token.Scopes);
    }

    private static McpAccessTokenDto ToDto(McpAccessToken t)
        => new(t.Id, t.Name, t.Scopes, t.CreatedAt, t.ExpiresAt, t.LastUsedAt);

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32); // 256 bits
        return TokenPrefix + Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}
