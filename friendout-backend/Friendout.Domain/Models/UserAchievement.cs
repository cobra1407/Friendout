using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// An achievement unlocked by a user.
    /// </summary>
    [Table("user_achievements")]
    public class UserAchievement
    {
        /// <summary>The identifier of the record.</summary>
        [Key]
        [Column("id")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>The identifier of the user who unlocked the achievement.</summary>
        [Required]
        [Column("user_id")]
        [MaxLength(191)]
        public string UserId { get; set; } = null!;

        /// <summary>The identifier of the unlocked achievement.</summary>
        [Required]
        [Column("achievement_id")]
        public int AchievementId { get; set; }

        /// <summary>When the achievement was unlocked (UTC).</summary>
        [Column("unlocked_at")]
        public DateTime UnlockedAt { get; set; } = DateTime.UtcNow;

        // Relations

        /// <summary>The user who unlocked the achievement.</summary>
        [ForeignKey("UserId")]
        public User User { get; set; } = null!;

        /// <summary>The unlocked achievement.</summary>
        [ForeignKey("AchievementId")]
        public Achievement Achievement { get; set; } = null!;
    }
}
