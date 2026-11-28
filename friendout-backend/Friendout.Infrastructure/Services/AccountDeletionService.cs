using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.User;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Options;
using Friendout.Infrastructure.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Friendout.Infrastructure.Services;

/// <summary>
/// Handles the out-of-band (no-login-required) account deletion flow.
/// See IAccountDeletionService for the full design rationale.
/// </summary>
public class AccountDeletionService : IAccountDeletionService
{
    private readonly FriendoutDbContext _db;
    private readonly INotificationDispatcher _notificationDispatcher;
    private readonly IAppLogService _appLog;
    private readonly AppOptions _appOptions;
    private readonly IConfiguration _configuration;
    private readonly IFileService _fileService;
    private const int TokenLifetimeHours = 1;
    private const int GracePeriodDays = 7;

    public AccountDeletionService(
        FriendoutDbContext db,
        INotificationDispatcher notificationDispatcher,
        IAppLogService appLog,
        IOptions<AppOptions> appOptions,
        IConfiguration configuration,
        IFileService fileService)
    {
        _db = db;
        _notificationDispatcher = notificationDispatcher;
        _appLog = appLog;
        _appOptions = appOptions.Value;
        _configuration = configuration;
        _fileService = fileService;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> RequestDeletionAsync(string email, bool deleteCreatedActivities)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .Include(u => u.Preferences)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        // No account for this email — still return success to avoid confirming
        // to a caller whether a given address has an account (email enumeration).
        if (user is null)
        {
            await _appLog.LogInfoAsync("AccountDeletion",
                "Deletion requested for an email with no matching account.");
            return ServiceResult<bool>.Success(true);
        }

        var request = new AccountDeletionRequest
        {
            Token = GenerateSecureToken(),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(TokenLifetimeHours),
            DeleteCreatedActivities = deleteCreatedActivities
        };

        _db.AccountDeletionRequests.Add(request);
        await _db.SaveChangesAsync();

        var confirmBaseUrl = _configuration["Frontend:AccountDeletionConfirmUrl"]
            ?? $"{_appOptions.Url}/account-deletion/confirm";
        var confirmUrl = $"{confirmBaseUrl}?token={Uri.EscapeDataString(request.Token)}";

        // Guid.Empty + RecipientEmail: force email delivery regardless of the user's
        // notification preferences — this is a security-sensitive confirmation link,
        // not a preference-gated notification. Same pattern used for access request emails.
        _ = _notificationDispatcher.DispatchNotificationAsync(
            Guid.Empty,
            NotificationType.AccountDeletionRequested,
            new Dictionary<string, string>
            {
                { "RecipientEmail", user.Email! },
                { "UserName", user.Name },
                { "UserEmail", user.Email! },
                { "ConfirmUrl", confirmUrl },
                { "AppUrl", _appOptions.Url },
                { "Locale", user.Preferences?.Locale ?? "en" }
            }
        );

        await _appLog.LogInfoAsync("AccountDeletion", $"Deletion requested for user {user.Id}");

        return ServiceResult<bool>.Success(true);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ScheduledDeletion>> ConfirmDeletionAsync(string token)
    {
        var request = await _db.AccountDeletionRequests
            .FirstOrDefaultAsync(r => r.Token == token);

        if (request is null || request.ExpiresAt < DateTime.UtcNow)
            return ServiceResult<ScheduledDeletion>.Failure("invalid_or_expired_token");

        var result = await ScheduleDeletionAsync(request.UserId, request.DeleteCreatedActivities);

        // The link is single-use: otherwise it could schedule the deletion again after a cancellation.
        if (result.IsSuccess)
        {
            _db.AccountDeletionRequests.RemoveRange(
                await _db.AccountDeletionRequests.Where(r => r.UserId == request.UserId).ToListAsync());
            await _db.SaveChangesAsync();
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> DeleteUserDataAsync(string userId, bool deleteCreatedActivities)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null)
            return ServiceResult<bool>.Failure("not_found");

        // The application must always keep at least one administrator.
        if (user.Role == UserRole.Admin &&
            !await _db.Users.AnyAsync(u => u.Role == UserRole.Admin && u.Id != userId))
            return ServiceResult<bool>.Failure("last_admin");

        // Files are only removed from disk once the database changes are saved.
        var filesToDelete = new List<(string FileName, FileCategory Category)>();
        AddIfUploaded(filesToDelete, user.AvatarUrl, FileCategory.UserAvatar);

        // Access requests are linked to the person by email only.
        if (!string.IsNullOrEmpty(user.Email))
        {
            var email = user.Email.ToLowerInvariant();
            _db.AccessRequests.RemoveRange(
                await _db.AccessRequests.Where(r => r.Email.ToLower() == email).ToListAsync());
        }

        // Purely-personal records: safe to remove entirely, nothing else references them.
        // Loaded and removed via RemoveRange (rather than ExecuteDeleteAsync) so this
        // works against every provider, including the InMemory provider used in tests,
        // which doesn't support bulk delete translation.
        _db.Accounts.RemoveRange(await _db.Accounts.Where(a => a.UserId == userId).ToListAsync());
        _db.RefreshTokens.RemoveRange(await _db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync());
        _db.AccountDeletionRequests.RemoveRange(await _db.AccountDeletionRequests.Where(r => r.UserId == userId).ToListAsync());
        _db.UserPreferences.RemoveRange(await _db.UserPreferences.Where(p => p.UserId == userId).ToListAsync());
        _db.UserNotificationPreferences.RemoveRange(await _db.UserNotificationPreferences.Where(p => p.UserId == userId).ToListAsync());
        _db.UserNotifications.RemoveRange(await _db.UserNotifications.Where(n => n.UserId == userId).ToListAsync());
        _db.UserAchievements.RemoveRange(await _db.UserAchievements.Where(a => a.UserId == userId).ToListAsync());
        _db.UserEquipment.RemoveRange(await _db.UserEquipment.Where(e => e.UserId == userId).ToListAsync());

        var equipmentLists = await _db.EquipmentLists.Where(l => l.UserId == userId).ToListAsync();
        var equipmentListIds = equipmentLists.Select(l => l.Id).ToList();
        var equipmentListItems = await _db.EquipmentListItems
            .Where(i => equipmentListIds.Contains(i.EquipmentListId))
            .ToListAsync();
        _db.EquipmentListItems.RemoveRange(equipmentListItems);
        _db.EquipmentLists.RemoveRange(equipmentLists);

        // This user's own participations in other people's activities: only affects
        // their own row, no one else's data — always safe to remove outright.
        _db.UserParticipation.RemoveRange(await _db.UserParticipation.Where(p => p.UserId == userId).ToListAsync());

        // Comments: authorship can't be reassigned without misattributing what someone
        // else wrote, so these are always removed outright (unlike activities below).
        _db.Comments.RemoveRange(await _db.Comments.Where(c => c.UserId == userId).ToListAsync());

        // Activities this user created.
        var createdActivities = await _db.Activities
            .Where(a => a.CreatedBy == userId)
            .Include(a => a.UserParticipations)
            .Include(a => a.Image)
            .ToListAsync();

        foreach (var activity in createdActivities)
        {
            var hasOtherParticipants = activity.UserParticipations.Any(p => p.UserId != userId);

            if (deleteCreatedActivities || !hasOtherParticipants)
            {
                // Either the user explicitly asked for this (consented, was warned it
                // affects others), or there's genuinely no one else to preserve it for.
                _db.Activities.Remove(activity);

                if (activity.Image is not null)
                {
                    AddIfUploaded(filesToDelete, activity.Image.Url, FileCategory.ActivityImage);
                    _db.Images.Remove(activity.Image);
                }
            }
            else
            {
                // Orphan it: keep the activity intact for other participants, but no
                // one owns/manages it anymore until a permissions system allows a
                // consenting participant to claim it.
                activity.CreatedBy = null;
            }
        }

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();

        foreach (var (fileName, category) in filesToDelete)
        {
            try
            {
                await _fileService.DeleteFileAsync(fileName, category);
            }
            catch (Exception ex)
            {
                // The account is already gone: a leftover file must not turn this into a failure.
                await _appLog.LogErrorAsync("AccountDeletion", $"Could not delete file {fileName}", ex);
            }
        }

        await _appLog.LogWarningAsync("AccountDeletion",
            $"Deleted user {userId} ({createdActivities.Count} created activities: " +
            $"{(deleteCreatedActivities ? "all deleted per user's choice" : "shared ones orphaned")})");

        return ServiceResult<bool>.Success(true);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ScheduledDeletion>> ScheduleDeletionAsync(
        string userId, bool deleteCreatedActivities)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null)
            return ServiceResult<ScheduledDeletion>.Failure("not_found");

        // A new request never postpones or changes a pending deletion.
        if (user.DeletionScheduledAt is { } pendingDate)
            return ServiceResult<ScheduledDeletion>.Success(new ScheduledDeletion(pendingDate, null));

        if (user.Role == UserRole.Admin &&
            !await _db.Users.AnyAsync(u =>
                u.Role == UserRole.Admin && u.Id != userId && u.DeletionScheduledAt == null))
            return ServiceResult<ScheduledDeletion>.Failure("last_admin");

        var cancelToken = GenerateSecureToken();
        var scheduledAt = DateTime.UtcNow.AddDays(GracePeriodDays);

        user.DeletionScheduledAt = scheduledAt;
        user.DeletionDeleteActivities = deleteCreatedActivities;
        user.DeletionCancelTokenHash = HashToken(cancelToken);

        _db.RefreshTokens.RemoveRange(await _db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync());
        await _db.SaveChangesAsync();

        await _appLog.LogInfoAsync("AccountDeletion",
            $"Deletion of user {userId} scheduled for {scheduledAt:u}");

        await SendScheduledEmailAsync(user, scheduledAt, cancelToken);

        return ServiceResult<ScheduledDeletion>.Success(new ScheduledDeletion(scheduledAt, cancelToken));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> CancelDeletionAsync(string userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null)
            return ServiceResult<bool>.Failure("not_found");

        if (user.DeletionScheduledAt is null)
            return ServiceResult<bool>.Failure("not_scheduled");

        await ClearScheduledDeletionAsync(user);
        return ServiceResult<bool>.Success(true);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> CancelDeletionByTokenAsync(string token)
    {
        var hash = HashToken(token);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.DeletionCancelTokenHash == hash);

        if (user?.DeletionScheduledAt is null || user.DeletionScheduledAt <= DateTime.UtcNow)
            return ServiceResult<bool>.Failure("invalid_or_expired_token");

        await ClearScheduledDeletionAsync(user);
        return ServiceResult<bool>.Success(true);
    }

    private async Task SendScheduledEmailAsync(User user, DateTime scheduledAt, string cancelToken)
    {
        if (string.IsNullOrEmpty(user.Email))
            return;

        var locale = await _db.UserPreferences
            .Where(p => p.UserId == user.Id)
            .Select(p => p.Locale)
            .FirstOrDefaultAsync() ?? "en";

        var cancelBaseUrl = _configuration["Frontend:AccountDeletionCancelUrl"]
            ?? $"{_appOptions.Url}/account-deletion/cancel";
        var dateFormat = locale == "fr" ? "dd/MM/yyyy HH:mm 'UTC'" : "yyyy-MM-dd HH:mm 'UTC'";

        // Guid.Empty + RecipientEmail: this security email ignores notification preferences.
        _ = _notificationDispatcher.DispatchNotificationAsync(
            Guid.Empty,
            NotificationType.AccountDeletionScheduled,
            new Dictionary<string, string>
            {
                { "RecipientEmail", user.Email },
                { "UserName", user.Name },
                { "UserEmail", user.Email },
                { "DeletionDate", scheduledAt.ToString(dateFormat, CultureInfo.InvariantCulture) },
                { "CancelUrl", $"{cancelBaseUrl}?token={Uri.EscapeDataString(cancelToken)}" },
                { "AppUrl", _appOptions.Url },
                { "Locale", locale }
            }
        );
    }

    private async Task ClearScheduledDeletionAsync(User user)
    {
        user.DeletionScheduledAt = null;
        user.DeletionDeleteActivities = false;
        user.DeletionCancelTokenHash = null;
        await _db.SaveChangesAsync();

        await _appLog.LogInfoAsync("AccountDeletion", $"Deletion cancelled for user {user.Id}");
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>
    /// Queues a file for deletion if the URL points to our own upload storage.
    /// External URLs (Discord/Google avatars) are ignored.
    /// </summary>
    private static void AddIfUploaded(
        List<(string FileName, FileCategory Category)> files, string? url, FileCategory category)
    {
        var marker = $"/uploads/{FileCategoryMapper.ResolveFolder(category)}/";
        if (url is null || !url.Contains(marker, StringComparison.OrdinalIgnoreCase))
            return;

        var fileName = url[(url.LastIndexOf('/') + 1)..];
        if (fileName.Length > 0)
            files.Add((fileName, category));
    }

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
