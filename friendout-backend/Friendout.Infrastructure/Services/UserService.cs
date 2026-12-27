using System;
using System.Linq;
using System.Threading.Tasks;
using Friendout.Domain.Constants;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.User;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Friendout.Infrastructure.Services;

/// <summary>
/// Default implementation of <see cref="IUserService"/>, backed by the database and the file storage.
/// </summary>
public class UserService : IUserService
{
    private readonly FriendoutDbContext _friendoutDbContext;
    private readonly IFileService _fileService;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserService"/> class.
    /// </summary>
    /// <param name="friendoutDbContext">The database context.</param>
    /// <param name="fileService">Stores and deletes uploaded avatars.</param>
    public UserService(FriendoutDbContext friendoutDbContext, IFileService fileService)
    {
        _friendoutDbContext = friendoutDbContext;
        _fileService = fileService;
    }

    /// <summary>
    /// Returns true if no real user exists in the database yet (used to assign Admin to the first user).
    /// The fake accounts of the development seeders do not count.
    /// </summary>
    private async Task<bool> IsFirstUserAsync()
    {
        return !await _friendoutDbContext.Users.AnyAsync(u =>
            u.Email == null || !u.Email.EndsWith(SeedAccounts.EmailDomain));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<User>> GetUserByProviderAccountIdAsync(
        ProviderEnum provider,
        string providerAccountId)
    {
        var account = await _friendoutDbContext.Accounts
            .Include(a => a.User)
            .FirstOrDefaultAsync(a =>
                a.Provider == provider &&
                a.ProviderAccountId == providerAccountId);

        if (account == null)
            return ServiceResult<User>.Failure("User not found for this provider.");

        return ServiceResult<User>.Success(account.User);
    }

    /// <summary>
    /// Creates or retrieves a user from an OAuth login.
    ///
    /// Three scenarios are handled:
    ///   1. The OAuth account (provider + providerId) already exists → return the linked user.
    ///   2. The OAuth account is new but the email is already used by another account
    ///      → link this new provider to the existing user (account linking).
    ///   3. Completely new user → create user + account.
    /// </summary>
    public async Task<ServiceResult<User>> CreateUserFromOAuthAsync(
        ProviderEnum provider,
        string providerId,
        string username,
        string? email,
        string? avatarUrl)
    {
        var strategy = _friendoutDbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _friendoutDbContext.Database.BeginTransactionAsync();

            // The OAuth account already exists → return its user directly.
            var existingAccount = await _friendoutDbContext.Accounts
                .Include(a => a.User)
                .FirstOrDefaultAsync(a =>
                    a.Provider == provider &&
                    a.ProviderAccountId == providerId);

            if (existingAccount != null)
            {
                await transaction.CommitAsync();
                return ServiceResult<User>.Success(existingAccount.User);
            }

            // Different provider but same email → link to existing user.
            User? user = null;

            if (!string.IsNullOrEmpty(email))
            {
                user = await _friendoutDbContext.Users
                    .FirstOrDefaultAsync(u => u.Email == email);
            }

            if (user != null)
            {
                // Link the new OAuth provider to the existing account.
                var linkedAccount = new Account
                {
                    Provider = provider,
                    ProviderAccountId = providerId,
                    UserId = user.Id
                };

                _friendoutDbContext.Accounts.Add(linkedAccount);
                await _friendoutDbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult<User>.Success(user);
            }

            // Brand-new user: create user then account.
            var isFirstUser = await IsFirstUserAsync();

            user = new User
            {
                Name = username,
                Email = email,
                Role = isFirstUser ? UserRole.Admin : UserRole.User,
                AvatarUrl = avatarUrl
            };

            _friendoutDbContext.Users.Add(user);
            await _friendoutDbContext.SaveChangesAsync();

            var account = new Account
            {
                Provider = provider,
                ProviderAccountId = providerId,
                UserId = user.Id
            };

            _friendoutDbContext.Accounts.Add(account);
            await _friendoutDbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            return ServiceResult<User>.Success(user);
        });
    }

    /// <inheritdoc />
    public async Task<ServiceResult<string>> GetUserEmailAsync(string  userId)
    {
        var user = await _friendoutDbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

        // check if user exists
        if (user is null)
        {
            return ServiceResult<string>.Failure("User not found");
        }

        if (user.Email != null) return ServiceResult<string>.Success(user.Email);

        return ServiceResult<string>.Failure("User has no email");
    }

    /// <inheritdoc />
    public async Task<ServiceResult<UserProfileDto>> GetUserProfileAsync(string userId)
    {
        var user = await _friendoutDbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
            return ServiceResult<UserProfileDto>.Failure("User not found");

        return ServiceResult<UserProfileDto>.Success(ToProfileDto(user));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<UserProfileDto>> UpdateUserProfileAsync(string userId, UpdateUserProfileDto dto)
    {
        var name = dto.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult<UserProfileDto>.Failure("Name cannot be empty.");
        if (name.Length > ValidationLimits.MaxNameLength)
            return ServiceResult<UserProfileDto>.Failure("Name is too long.");

        var user = await _friendoutDbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
            return ServiceResult<UserProfileDto>.Failure("User not found");

        user.Name = name;
        user.UpdatedAt = DateTime.UtcNow;
        await _friendoutDbContext.SaveChangesAsync();

        return ServiceResult<UserProfileDto>.Success(ToProfileDto(user));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<UserProfileDto>> UploadAvatarAsync(string userId, FileUpload avatar)
    {
        var user = await _friendoutDbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
            return ServiceResult<UserProfileDto>.Failure("User not found");

        string newFileName;
        try
        {
            newFileName = await _fileService.SaveFileAsync(avatar, FileCategory.UserAvatar);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<UserProfileDto>.Failure($"Invalid image: {ex.Message}");
        }

        var newUrl = _fileService.GetFileUrl(newFileName, FileCategory.UserAvatar);

        // Delete the previous avatar from disk (best-effort) if it was one of our own uploads.
        // Never touch an OAuth-provided avatar URL — those live on Discord/Google's own servers.
        var previousFileName = ExtractUploadedAvatarFileName(user.AvatarUrl);
        if (!string.IsNullOrWhiteSpace(previousFileName))
        {
            try { await _fileService.DeleteFileAsync(previousFileName, FileCategory.UserAvatar); }
            catch { /* best-effort cleanup */ }
        }

        user.AvatarUrl = newUrl;
        user.UpdatedAt = DateTime.UtcNow;
        await _friendoutDbContext.SaveChangesAsync();

        return ServiceResult<UserProfileDto>.Success(ToProfileDto(user));
    }

    /// <summary>
    /// Clears the user's avatar entirely, falling back to the frontend's generated avatar
    /// (initials + background color) rather than restoring any previous OAuth/custom image.
    /// </summary>
    public async Task<ServiceResult<UserProfileDto>> ResetAvatarAsync(string userId)
    {
        var user = await _friendoutDbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
            return ServiceResult<UserProfileDto>.Failure("User not found");

        var previousFileName = ExtractUploadedAvatarFileName(user.AvatarUrl);
        if (!string.IsNullOrWhiteSpace(previousFileName))
        {
            try { await _fileService.DeleteFileAsync(previousFileName, FileCategory.UserAvatar); }
            catch { /* best-effort cleanup */ }
        }

        user.AvatarUrl = null;
        user.UpdatedAt = DateTime.UtcNow;
        await _friendoutDbContext.SaveChangesAsync();

        return ServiceResult<UserProfileDto>.Success(ToProfileDto(user));
    }

    private static UserProfileDto ToProfileDto(User user)
    {
        return new UserProfileDto(user.Name, user.Email, user.AvatarUrl, !string.IsNullOrEmpty(user.AvatarUrl),
            user.DeletionScheduledAt);
    }

    /// <summary>
    /// Returns the on-disk file name of the given avatar URL if (and only if) it was uploaded
    /// through our own /uploads/users/avatars storage — never for OAuth avatar URLs, which
    /// point to external Discord/Google CDNs and must never be deleted.
    /// </summary>
    private static string? ExtractUploadedAvatarFileName(string? avatarUrl)
    {
        if (string.IsNullOrEmpty(avatarUrl))
            return null;

        if (!avatarUrl.Contains("/uploads/users/avatars/", StringComparison.OrdinalIgnoreCase))
            return null;

        var parts = avatarUrl.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[^1] : null;
    }
}
