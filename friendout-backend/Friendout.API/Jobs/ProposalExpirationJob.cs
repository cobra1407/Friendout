using Friendout.Infrastructure.Interfaces;
using Quartz;

namespace friendout_backend.Jobs;

/// <summary>
/// Hourly lifecycle of proposals: open proposals whose deadline passed more than the grace period
/// ago expire, and proposals that have been expired for long enough are deleted with their images.
/// Without it, forgotten proposals would stay open forever.
/// </summary>
[DisallowConcurrentExecution]
public class ProposalExpirationJob : IJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProposalExpirationJob> _logger;

    /// <summary>
    /// Creates the job.
    /// </summary>
    /// <param name="scopeFactory">Creates the scope that gives the job its own services.</param>
    /// <param name="logger">Logger of the job.</param>
    public ProposalExpirationJob(IServiceScopeFactory scopeFactory, ILogger<ProposalExpirationJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// Expires the overdue proposals, then purges the old expired ones. Unexpected errors are
    /// logged and not rethrown.
    /// </summary>
    /// <param name="context">Quartz execution context.</param>
    /// <param name="cancellationToken">Cancels the run, for example when the application stops.</param>
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IProposalService>();

            var expired = await service.ExpireOverdueProposalsAsync();
            var purged = await service.PurgeExpiredProposalsAsync();

            if (expired > 0 || purged > 0)
                _logger.LogInformation("ProposalExpirationJob: {Expired} proposals expired, {Purged} purged.", expired, purged);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "ProposalExpirationJob: unexpected error.");
        }
    }
}
