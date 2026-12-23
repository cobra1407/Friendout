using Microsoft.EntityFrameworkCore;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;

namespace Friendout.Domain.Context
{
    /// <summary>
    /// The Entity Framework Core database context of Friendout: one <see cref="DbSet{TEntity}"/> per table.
    /// </summary>
    /// <param name="options">The options used to configure the context (provider, connection string...).</param>
    public class FriendoutDbContext(DbContextOptions<FriendoutDbContext> options) : DbContext(options)
    {
        // DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Activity> Activities { get; set; }
        public DbSet<SubActivity> SubActivities { get; set; }
        public DbSet<UserParticipation> UserParticipation { get; set; }
        public DbSet<ActivityComment> Comments { get; set; }
        public DbSet<Image> Images { get; set; }
        public DbSet<Equipment> Equipment { get; set; }
        public DbSet<UserEquipment> UserEquipment { get; set; }
        public DbSet<ActivityEquipment> ActivityEquipment { get; set; }
        public DbSet<EquipmentList> EquipmentLists { get; set; }
        public DbSet<EquipmentListItem> EquipmentListItems { get; set; }
        public DbSet<Achievement> Achievements { get; set; }
        public DbSet<UserAchievement> UserAchievements { get; set; }
        public DbSet<Localisation> Localisations { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<AllowedGuild> AllowedGuilds { get; set; }
        public DbSet<AllowedEmail> AllowedEmails { get; set; }
        public DbSet<AccessRequest> AccessRequests { get; set; }
        public DbSet<AppLog> AppLogs { get; set; }
        public DbSet<AppSetting> AppSettings { get; set; }
        public DbSet<UserPreferences> UserPreferences { get; set; }
        public DbSet<UserNotificationPreferences> UserNotificationPreferences { get; set; }
        public DbSet<UserNotification> UserNotifications { get; set; }
        public DbSet<AccountDeletionRequest> AccountDeletionRequests { get; set; }
        public DbSet<McpAccessToken> McpAccessTokens { get; set; }
        public DbSet<Proposal> Proposals { get; set; }
        public DbSet<ProposalInterest> ProposalInterests { get; set; }
        public DbSet<ProposalAvailability> ProposalAvailabilities { get; set; }
        public DbSet<ProposalImage> ProposalImages { get; set; }
        public DbSet<ProposalExcludedDay> ProposalExcludedDays { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(e => e.Email).IsUnique();

                entity.HasMany(e => e.Accounts)
                    .WithOne(e => e.User)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // SetNull rather than Cascade: deleting a user should orphan the
                // activities they created (CreatedBy → null), never silently delete
                // activities other participants are counting on. The account-deletion
                // service handles the actual orphan-vs-delete decision explicitly before
                // removing the user row; this DB-level default is a safety net for any
                // other code path that might delete a user.
                entity.HasMany(e => e.CreatedActivities)
                    .WithOne(e => e.Creator)
                    .HasForeignKey(e => e.CreatedBy)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasMany(e => e.UserParticipation)
                    .WithOne(e => e.User)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(e => e.Comments)
                    .WithOne(e => e.User)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.UserEquipments)
                    .WithOne(e => e.User)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.UserAchievements)
                    .WithOne(e => e.User)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Preferences)
                    .WithOne(e => e.User)
                    .HasForeignKey<UserPreferences>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.NotificationPreferences)
                    .WithOne(e => e.User)
                    .HasForeignKey<UserNotificationPreferences>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.Notifications)
                    .WithOne(e => e.User)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserNotification>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.UserId, e.IsRead });
                entity.HasIndex(e => e.CreatedAt);
                entity.Property(e => e.Type).HasConversion<string>();
            });

            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasIndex(e => new { e.Provider, e.ProviderAccountId }).IsUnique();
                entity.HasIndex(e => e.UserId);

                // Stored as the DB has always stored it ("DISCORD", "GOOGLE", per ProviderEnum's
                // [EnumMember] values) rather than EF's default enum-to-string ("Discord"),
                // so existing rows keep working without a data migration.
                entity.Property(e => e.Provider)
                    .HasConversion(
                        v => v.GetEnumMemberValue(),
                        v => v.ParseEnumMemberValue<ProviderEnum>());
            });

            modelBuilder.Entity<Activity>(entity =>
            {
                entity.HasIndex(e => e.CreatedBy);
                entity.HasIndex(e => e.StartAt);
                entity.HasIndex(e => new { e.StartAt, e.ReminderSentAt });

                entity.HasIndex(e => e.ShareToken)
                    .IsUnique()
                    .HasFilter("`share_token` IS NOT NULL");

                entity.HasOne(e => e.Image)
                    .WithMany()
                    .HasForeignKey(e => e.ImageId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasMany(e => e.SubActivities)
                    .WithOne(e => e.Activity)
                    .HasForeignKey(e => e.ActivityId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.UserParticipations)
                    .WithOne(e => e.Activity)
                    .HasForeignKey(e => e.ActivityId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(e => e.Comments)
                    .WithOne(e => e.Activity)
                    .HasForeignKey(e => e.ActivityId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ActivityEquipments)
                    .WithOne(e => e.Activity)
                    .HasForeignKey(e => e.ActivityId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SubActivity>(entity =>
            {
                entity.HasIndex(e => e.ActivityId);

                entity.HasMany(e => e.UserParticipations)
                    .WithOne(e => e.SubActivity)
                    .HasForeignKey(e => e.SubActivityId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<UserParticipation>(entity =>
            {
                entity.HasIndex(e => e.ActivityId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.Id }).IsUnique();
                entity.HasIndex(e => new { e.UserId, e.ActivityId, e.SubActivityId }).IsUnique();

                entity.HasOne(e => e.Activity)
                    .WithMany(e => e.UserParticipations)
                    .HasForeignKey(e => e.ActivityId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.SubActivity)
                    .WithMany(e => e.UserParticipations)
                    .HasForeignKey(e => e.SubActivityId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.User)
                    .WithMany(e => e.UserParticipation)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ActivityComment>(entity =>
            {
                entity.HasIndex(e => e.ActivityId);
            });

            modelBuilder.Entity<Equipment>(entity =>
            {
                entity.HasIndex(e => e.Name).IsUnique();

                entity.HasMany(e => e.UserEquipments)
                    .WithOne(e => e.Equipment)
                    .HasForeignKey(e => e.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ActivityEquipments)
                    .WithOne(e => e.Equipment)
                    .HasForeignKey(e => e.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserEquipment>(entity =>
            {
                entity.HasKey(e => new { e.UserId, e.EquipmentId, e.ActivityId });

                entity.HasOne(e => e.User)
                    .WithMany(e => e.UserEquipments)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Equipment)
                    .WithMany(e => e.UserEquipments)
                    .HasForeignKey(e => e.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Activity)
                    .WithMany(e => e.UserEquipments)
                    .HasForeignKey(e => e.ActivityId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ActivityEquipment>(entity =>
            {
                entity.HasIndex(e => new { e.ActivityId, e.EquipmentId }).IsUnique();
            });

            modelBuilder.Entity<EquipmentList>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.UserId, e.Name }).IsUnique();

                entity.HasOne(e => e.User)
                    .WithMany(e => e.EquipmentLists)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.Items)
                    .WithOne(e => e.EquipmentList)
                    .HasForeignKey(e => e.EquipmentListId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<EquipmentListItem>(entity =>
            {
                entity.HasIndex(e => e.EquipmentListId);
            });

            modelBuilder.Entity<UserAchievement>(entity =>
            {
                entity.HasIndex(e => new { e.UserId, e.AchievementId }).IsUnique();
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.AchievementId);

                entity.HasOne(e => e.User)
                    .WithMany(e => e.UserAchievements)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Achievement)
                    .WithMany(e => e.UserAchievements)
                    .HasForeignKey(e => e.AchievementId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasKey(e => e.Token);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.ExpiresAt);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<McpAccessToken>(entity =>
            {
                entity.HasIndex(e => e.TokenHash).IsUnique();
                entity.HasIndex(e => e.UserId);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AllowedGuild>(entity =>
            {
                entity.HasIndex(e => e.GuildId).IsUnique();
            });

            modelBuilder.Entity<AllowedEmail>(entity =>
            {
                entity.HasIndex(e => e.Email).IsUnique();
            });

            modelBuilder.Entity<AppLog>(entity =>
            {
                entity.HasIndex(e => e.Level);
                entity.HasIndex(e => e.CreatedAt);
                entity.Property(e => e.Level).HasConversion<string>();
            });

            modelBuilder.Entity<AccountDeletionRequest>(entity =>
            {
                entity.HasKey(e => e.Token);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.ExpiresAt);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AccessRequest>(entity =>
            {
                entity.HasIndex(e => e.Email);
                entity.HasIndex(e => e.Status);
            });

            modelBuilder.Entity<Proposal>(entity =>
            {
                entity.HasIndex(e => e.CreatedBy);
                entity.HasIndex(e => e.Status);
                entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);

                // Cascade: a proposal without its organizer can never be confirmed, so it goes
                // with the account (unlike activities, which other participants count on).
                entity.HasOne(e => e.Creator)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedBy)
                    .OnDelete(DeleteBehavior.Cascade);

                // SetNull: deleting the resulting activity must not delete the proposal's history.
                entity.HasOne(e => e.ConvertedActivity)
                    .WithMany()
                    .HasForeignKey(e => e.ConvertedActivityId)
                    .OnDelete(DeleteBehavior.SetNull);

                // SetNull: the proposal outlives its place; the service removes the orphaned
                // localisation row when it deletes the proposal.
                entity.HasOne(e => e.Localisation)
                    .WithMany()
                    .HasForeignKey(e => e.LocalisationId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasMany(e => e.Images)
                    .WithOne(e => e.Proposal)
                    .HasForeignKey(e => e.ProposalId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.Interests)
                    .WithOne(e => e.Proposal)
                    .HasForeignKey(e => e.ProposalId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ExcludedDays)
                    .WithOne(e => e.Proposal)
                    .HasForeignKey(e => e.ProposalId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProposalExcludedDay>(entity =>
            {
                // A day is excluded once per proposal.
                entity.HasIndex(e => new { e.ProposalId, e.Date }).IsUnique();
            });

            modelBuilder.Entity<ProposalInterest>(entity =>
            {
                // One answer per user and proposal.
                entity.HasIndex(e => new { e.ProposalId, e.UserId }).IsUnique();
                entity.HasIndex(e => e.UserId);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.Availabilities)
                    .WithOne(e => e.Interest)
                    .HasForeignKey(e => e.InterestId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProposalImage>(entity =>
            {
                // An image appears once per proposal; the position is not unique so images
                // can be reordered without transient collisions.
                entity.HasIndex(e => new { e.ProposalId, e.ImageId }).IsUnique();
                entity.HasIndex(e => new { e.ProposalId, e.SortOrder });

                // Cascade removes the link when the image is deleted. The reverse is the
                // service's job: deleting a proposal must also delete its images and files.
                entity.HasOne(e => e.Image)
                    .WithMany()
                    .HasForeignKey(e => e.ImageId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProposalAvailability>(entity =>
            {
                // One row per user and day.
                entity.HasIndex(e => new { e.InterestId, e.Date }).IsUnique();
            });

            // Seed default access restriction settings.
            modelBuilder.Entity<AppSetting>().HasData(
                new AppSetting { Key = "discord_restricted", Value = "false", UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new AppSetting { Key = "google_restricted",  Value = "false", UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) }
            );
        }
    }
}
