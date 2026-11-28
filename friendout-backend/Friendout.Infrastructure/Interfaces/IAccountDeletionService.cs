using System;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.User;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// A pending account deletion. CancelToken is the raw token to send by email; it is only
/// returned when the deletion has just been scheduled.
/// </summary>
public record ScheduledDeletion(DateTime ScheduledAt, string? CancelToken);

/// <summary>
/// Handles the out-of-band (no-login-required) account deletion flow.
///
/// This exists for users who can no longer authenticate — e.g. an admin revoked the
/// Discord guild that used to grant them access — but who still need a way to exercise
/// their right to erasure. The account row itself is always hard-deleted; activities the
/// user created are either orphaned (CreatedBy set to null, so other participants keep
/// their content) or deleted entirely, depending on the user's choice and whether anyone
/// else is involved. See IAccountDeletionService.DeleteUserDataAsync for the exact rules.
/// </summary>
public interface IAccountDeletionService
{
    /// <summary>
    /// Starts a deletion request for the given email, if it belongs to an existing account.
    /// Always returns success regardless of whether the email exists, to avoid leaking
    /// which addresses have an account (same reasoning as access requests). The
    /// deleteCreatedActivities choice is stored on the request and applied at confirmation.
    /// </summary>
    Task<ServiceResult<bool>> RequestDeletionAsync(string email, bool deleteCreatedActivities);

    /// <summary>
    /// Confirms a deletion request using the token from the confirmation email, applying
    /// the deleteCreatedActivities choice captured when the request was made. The deletion is
    /// scheduled (see ScheduleDeletionAsync), not applied immediately. The link is single-use.
    /// </summary>
    Task<ServiceResult<ScheduledDeletion>> ConfirmDeletionAsync(string token);

    /// <summary>
    /// Shared cleanup logic used by the email flow above, the in-app "delete my account"
    /// action and the admin "delete user" action. Fails with "last_admin" if the user is
    /// the only administrator.
    ///
    /// Always removes the user row entirely (no anonymized "ghost" accounts). Before that:
    /// - Purely-personal records (OAuth links, tokens, preferences, notifications,
    ///   equipment lists, access requests) are deleted outright.
    /// - Uploaded files (custom avatar, images of deleted activities) are removed from disk.
    /// - The user's own participations in other people's activities are deleted outright
    ///   (only affects their own row, no one else's data).
    /// - Comments authored by the user are deleted outright (authorship can't be
    ///   reassigned without misattributing what someone else wrote).
    /// - Activities the user created are handled per deleteCreatedActivities:
    ///   - If true: deleted entirely, regardless of other participants (explicit,
    ///     consented choice — the person was warned this affects others too).
    ///   - If false (default): orphaned (CreatedBy set to null) when other participants
    ///     are involved, so the activity stays intact for them; deleted outright when
    ///     the user was the only one involved, since nothing is left to preserve.
    /// </summary>
    Task<ServiceResult<bool>> DeleteUserDataAsync(string userId, bool deleteCreatedActivities);

    /// <summary>
    /// Schedules the account for deletion after the grace period and revokes its refresh tokens.
    /// If a deletion is already pending, nothing changes: the existing date is returned and
    /// CancelToken is null. Fails with "not_found", or "last_admin" if no other administrator
    /// would remain (administrators with a pending deletion do not count).
    /// </summary>
    Task<ServiceResult<ScheduledDeletion>> ScheduleDeletionAsync(string userId, bool deleteCreatedActivities);

    /// <summary>
    /// Cancels the pending deletion of a signed-in user. Fails with "not_found" or "not_scheduled".
    /// </summary>
    Task<ServiceResult<bool>> CancelDeletionAsync(string userId);

    /// <summary>
    /// Cancels a pending deletion using the token sent by email, as long as the scheduled date
    /// has not passed. Fails with "invalid_or_expired_token".
    /// </summary>
    Task<ServiceResult<bool>> CancelDeletionByTokenAsync(string token);
}
