using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Friendout.Domain.Enums;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// A user's answer to an activity, or to one of its sub-activities when
    /// <see cref="SubActivityId"/> is set.
    /// </summary>
    [Table("user_participations")]
    public class UserParticipation
    {
        /// <summary>The identifier of the participation.</summary>
        [Key]
        [Column("id")]
        [MaxLength(191)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>The identifier of the activity.</summary>
        [Required]
        [Column("activity_id")]
        [MaxLength(191)]
        public string ActivityId { get; set; } = null!;

        /// <summary>The identifier of the sub-activity, or <c>null</c> for the main activity.</summary>
        [Column("sub_activity_id")]
        [MaxLength(191)]
        public string? SubActivityId { get; set; }

        /// <summary>The identifier of the participating user.</summary>
        [Required]
        [Column("user_id")]
        [MaxLength(191)]
        public string UserId { get; set; } = null!;

        /// <summary>The user's answer.</summary>
        [Required]
        [Column("status")]
        public ParticipationStatus Status { get; set; }

        // Relations

        /// <summary>The activity.</summary>
        [ForeignKey("ActivityId")]
        public Activity Activity { get; set; } = null!;

        /// <summary>The sub-activity, if the participation concerns one.</summary>
        [ForeignKey("SubActivityId")]
        public SubActivity? SubActivity { get; set; }

        /// <summary>The participating user.</summary>
        [ForeignKey("UserId")]
        public User User { get; set; } = null!;

        /// <summary>When the participation was created (UTC).</summary>
        [Required]
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>When the participation was last changed (UTC); <c>null</c> if never.</summary>
        [Column("updated_at")]
        public DateTime? UpdatedAt { get; set; }
    }
}
