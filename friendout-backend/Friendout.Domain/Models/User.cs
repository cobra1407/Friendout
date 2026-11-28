using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Friendout.Domain.Enums;

namespace Friendout.Domain.Models
{
    [Table("users")]
    public class User
    {
        [Key]
        [Column("id")]
        [MaxLength(191)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [Column("name")]
        [MaxLength(191)]
        public string Name { get; set; } = null!;

        [Column("email")]
        [MaxLength(191)]
        public string? Email { get; set; }

        [Required]
        [Column("role")]
        public UserRole Role { get; set; } = UserRole.User;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [Column("avatar_url")]
        [MaxLength(255)]
        public string? AvatarUrl { get; set; } = null;

        /// <summary>
        /// UTC date after which the account will be permanently deleted. Null when no deletion is pending.
        /// </summary>
        [Column("deletion_scheduled_at")]
        public DateTime? DeletionScheduledAt { get; set; }

        /// <summary>
        /// Choice made with the pending deletion: also delete created activities that others take part in.
        /// </summary>
        [Column("deletion_delete_activities")]
        public bool DeletionDeleteActivities { get; set; }

        /// <summary>
        /// SHA-256 hash (hex) of the token that cancels the pending deletion. The raw token is only sent by email.
        /// </summary>
        [Column("deletion_cancel_token_hash")]
        [MaxLength(64)]
        public string? DeletionCancelTokenHash { get; set; }

        // Relations
        public ICollection<Account> Accounts { get; set; } = new List<Account>();
        public ICollection<Activity> CreatedActivities { get; set; } = new List<Activity>();
        public ICollection<UserParticipation> UserParticipation { get; set; } = new List<UserParticipation>();
        public ICollection<ActivityComment> Comments { get; set; } = new List<ActivityComment>();
        public ICollection<UserEquipment> UserEquipments { get; set; } = new List<UserEquipment>();
        public ICollection<EquipmentList> EquipmentLists { get; set; } = new List<EquipmentList>();
        public ICollection<UserAchievement> UserAchievements { get; set; } = new List<UserAchievement>();
        public ICollection<UserNotification> Notifications { get; set; } = new List<UserNotification>();
        public UserPreferences? Preferences { get; set; }
        public UserNotificationPreferences? NotificationPreferences { get; set; }
    }
}
