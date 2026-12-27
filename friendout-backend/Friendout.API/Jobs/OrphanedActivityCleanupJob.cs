using Friendout.Domain.Context;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace friendout_backend.Jobs;

/// <summary>
/// Daily cleanup of orphaned activities (CreatedBy = null, left behind when their
/// creator's account was deleted and other participants were still involved).
///
/// Orphaned activities are kept around for a 30-day grace period after their date so
/// participants can still revisit comments/photos/memories, then permanently removed —
/// otherwise they'd accumulate forever with no owner able to manage or delete them.
/// </summary>
[DisallowConcurrentExecution]
public class OrphanedActivityCleanupJob : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrphanedActivityCleanupJob> _logger;
    private const int GracePeriodDays = 30;

    /// <summary>
    /// Creates the job.
    /// </summary>
    /// <param name="scopeFactory">Creates the scope that gives the job its own database context.</param>
    /// <param name="logger">Logger of the job.</param>
    public OrphanedActivityCleanupJob(IServiceScopeFactory scopeFactory, ILogger<OrphanedActivityCleanupJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// Removes the orphaned activities that started more than 30 days ago. Unexpected errors
    /// are logged and not rethrown.
    /// </summary>
    /// <param name="context">Quartz execution context.</param>
    /// <param name="cancellationToken">Cancels the run, for example when the application stops.</param>
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FriendoutDbContext>();

            var cutoff = DateTime.UtcNow.AddDays(-GracePeriodDays);

            var fileService = scope.ServiceProvider.GetRequiredService<IFileService>();

            var toDelete = await db.Activities
                .Include(a => a.Image)
                .Where(a => a.CreatedBy == null && a.StartAt < cutoff)
                .ToListAsync(cancellationToken);

            if (toDelete.Count == 0)
            {
                _logger.LogInformation("OrphanedActivityCleanupJob: no orphaned activities to remove.");
                return;
            }

            var images = toDelete.Where(a => a.Image is not null).Select(a => a.Image!).ToList();

            db.Activities.RemoveRange(toDelete);
            db.Images.RemoveRange(images);
            await db.SaveChangesAsync(cancellationToken);

            // Files are only removed from disk once the database changes are saved.
            foreach (var image in images)
            {
                var fileName = image.Url[(image.Url.LastIndexOf('/') + 1)..];
                if (fileName.Length == 0)
                    continue;

                try
                {
                    await fileService.DeleteFileAsync(fileName, FileCategory.ActivityImage);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "OrphanedActivityCleanupJob: could not delete image {FileName}", fileName);
                }
            }

            _logger.LogWarning(
                "OrphanedActivityCleanupJob removed {Count} orphaned activities older than {Cutoff:yyyy-MM-dd}",
                toDelete.Count, cutoff);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "OrphanedActivityCleanupJob: unexpected error.");
        }
    }
}
