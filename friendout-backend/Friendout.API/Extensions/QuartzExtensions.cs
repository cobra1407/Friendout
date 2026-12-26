using friendout_backend.Jobs;
using Quartz;

namespace friendout_backend.Extensions;

/// <summary>
/// Registration of the background jobs run by Quartz.
/// </summary>
public static class QuartzExtensions
{
    /// <summary>
    /// Registers Quartz and the four scheduled jobs: the activity reminders (every hour on the
    /// hour), the cleanup of orphaned activities (daily at 3:30 AM), the scheduled account
    /// deletions (every hour at quarter past) and the expiration of proposals (every hour at :45). On shutdown, running jobs are allowed to finish.
    /// </summary>
    public static IServiceCollection AddAppQuartz(this IServiceCollection services)
    {
        services
            .AddQuartz(q =>
            {
                var reminderJobKey = new JobKey("ActivityReminder");

                q.AddJob<ActivityReminderJob>(opts => opts.WithIdentity(reminderJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(reminderJobKey)
                    .WithIdentity("ActivityReminder-trigger")
                    .WithCronSchedule("0 0 * * * ?") // every hour on the hour
                );

                var orphanCleanupJobKey = new JobKey("OrphanedActivityCleanup");

                q.AddJob<OrphanedActivityCleanupJob>(opts => opts.WithIdentity(orphanCleanupJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(orphanCleanupJobKey)
                    .WithIdentity("OrphanedActivityCleanup-trigger")
                    .WithCronSchedule("0 30 3 * * ?") // once a day at 3:30 AM
                );

                var accountDeletionJobKey = new JobKey("ScheduledAccountDeletion");

                q.AddJob<ScheduledAccountDeletionJob>(opts => opts.WithIdentity(accountDeletionJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(accountDeletionJobKey)
                    .WithIdentity("ScheduledAccountDeletion-trigger")
                    .WithCronSchedule("0 15 * * * ?") // every hour at quarter past
                );

                var proposalExpirationJobKey = new JobKey("ProposalExpiration");

                q.AddJob<ProposalExpirationJob>(opts => opts.WithIdentity(proposalExpirationJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(proposalExpirationJobKey)
                    .WithIdentity("ProposalExpiration-trigger")
                    .WithCronSchedule("0 45 * * * ?") // every hour at :45
                );
            })
            .AddQuartzHostedService(options =>
            {
                // wait for running jobs to complete before shutdown
                options.WaitForJobsToComplete = true;
            });

        return services;
    }
}
