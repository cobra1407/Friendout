using Friendout.Domain.Context;
using Friendout.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace friendout_backend.Jobs;

/// <summary>
/// Permanently deletes the accounts whose deletion grace period is over.
///
/// Each account is processed in its own scope, so that a failure cannot leave pending
/// changes behind in the DbContext used for the next one.
/// </summary>
[DisallowConcurrentExecution]
public class ScheduledAccountDeletionJob : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScheduledAccountDeletionJob> _logger;

    /// <summary>
    /// Creates the job.
    /// </summary>
    /// <param name="scopeFactory">Creates a scope for the list of due accounts and one per deleted account.</param>
    /// <param name="logger">Logger of the job.</param>
    public ScheduledAccountDeletionJob(IServiceScopeFactory scopeFactory, ILogger<ScheduledAccountDeletionJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// Deletes, one at a time, the accounts whose scheduled deletion date has passed. Unexpected
    /// errors are logged and not rethrown; an account that could not be deleted stays pending
    /// and is retried on the next run.
    /// </summary>
    /// <param name="context">Quartz execution context.</param>
    /// <param name="cancellationToken">Cancels the run, for example when the application stops.</param>
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            List<string> dueUserIds;
            await using (var scope = _scopeFactory.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<FriendoutDbContext>();
                var now = DateTime.UtcNow;

                dueUserIds = await db.Users
                    .Where(u => u.DeletionScheduledAt != null && u.DeletionScheduledAt <= now)
                    .Select(u => u.Id)
                    .ToListAsync(cancellationToken);
            }

            foreach (var userId in dueUserIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await DeleteAccountAsync(userId, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "ScheduledAccountDeletionJob: unexpected error.");
        }
    }

    private async Task DeleteAccountAsync(string userId, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FriendoutDbContext>();
            var deletionService = scope.ServiceProvider.GetRequiredService<IAccountDeletionService>();

            // Read again: the deletion may have been cancelled since the list was built.
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user?.DeletionScheduledAt is null || user.DeletionScheduledAt > DateTime.UtcNow)
                return;

            var result = await deletionService.DeleteUserDataAsync(userId, user.DeletionDeleteActivities);
            if (result.IsSuccess)
                return;

            var appLog = scope.ServiceProvider.GetRequiredService<IAppLogService>();
            await appLog.LogWarningAsync("AccountDeletion",
                $"Scheduled deletion of user {userId} refused: {result.ErrorMessage}");

            // The last administrator must be kept: drop the request instead of retrying forever.
            if (result.ErrorMessage == "last_admin")
                await deletionService.CancelDeletionAsync(userId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The request stays pending and is retried on the next run.
            _logger.LogError(ex, "ScheduledAccountDeletionJob: could not delete user {UserId}.", userId);
        }
    }
}
