using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Friendout.Domain.Context;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Friendout.Infrastructure.Services;

/// <summary>
/// Handles all refresh token operations: creation, validation, rotation, and revocation.
///
/// Security design:
/// - Tokens are 256-bit random values (cryptographically secure).
/// - Only their SHA-256 hash is stored: reading the database does not give usable tokens.
/// - Each token is single-use: consuming it immediately creates a new one (rotation).
/// - A rotated token is kept, flagged IsRevoked, until it expires. Presenting it again means
///   two parties hold it, so every session of that user is ended.
/// - Logout and login delete tokens instead of flagging them, so that an old device presenting
///   one is simply refused and does not end the current session.
/// </summary>
public class RefreshTokenService : IRefreshTokenService
{
    private readonly FriendoutDbContext _db;
    private readonly ILogger<RefreshTokenService> _logger;
    private const int TokenLifetimeDays = 30;

    public RefreshTokenService(FriendoutDbContext db, ILogger<RefreshTokenService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string> CreateAsync(string userId)
    {
        var rawToken = GenerateSecureToken();

        var refreshToken = new RefreshToken
        {
            Token     = HashToken(rawToken),
            UserId    = userId,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(TokenLifetimeDays),
            IsRevoked = false,
        };

        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync();

        return rawToken;
    }

    /// <inheritdoc />
    public async Task<RefreshToken?> ValidateAsync(string token)
    {
        var hash = HashToken(token);
        var refreshToken = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == hash);

        if (refreshToken is null)       return null; // token not found
        if (refreshToken.ExpiresAt < DateTime.UtcNow) return null; // expired

        if (refreshToken.IsRevoked)
        {
            _logger.LogWarning(
                "Rotated refresh token presented again for user {UserId}: ending all sessions.",
                refreshToken.UserId);
            await RevokeAllAsync(refreshToken.UserId);
            return null;
        }

        return refreshToken;
    }

    /// <inheritdoc />
    public async Task RevokeAsync(string token)
    {
        var hash = HashToken(token);
        var refreshToken = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == hash);

        if (refreshToken is null) return;

        _db.RefreshTokens.Remove(refreshToken);
        await _db.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task<string> RotateAsync(string oldToken, string userId)
    {
        // Flag the old token first — it must never be usable again.
        var hash = HashToken(oldToken);
        var previous = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == hash);

        if (previous is not null)
            previous.IsRevoked = true;

        // Issue a fresh token for the same user (saved together with the flag above).
        return await CreateAsync(userId);
    }

    /// <inheritdoc />
    public async Task RevokeAllAsync(string userId)
    {
        _db.RefreshTokens.RemoveRange(
            await _db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync());
        await _db.SaveChangesAsync();
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>
    /// Generates a cryptographically secure random token (256 bits, URL-safe base64).
    /// </summary>
    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32); // 256 bits
        return Convert.ToBase64String(bytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');
    }
}
