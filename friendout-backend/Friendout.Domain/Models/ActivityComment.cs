using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// A comment posted by a user under an activity.
    /// </summary>
    [Table("activity_comments")]
    public class ActivityComment
    {
        /// <summary>The comment identifier.</summary>
        [Key]
        [Column("id", TypeName = "varchar(191)")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>The identifier of the commented activity.</summary>
        [Required]
        [Column("activity_id", TypeName = "varchar(191)")]
        public string ActivityId { get; set; } = null!;

        /// <summary>The identifier of the author.</summary>
        [Required]
        [Column("user_id", TypeName = "varchar(191)")]
        public string UserId { get; set; } = null!;

        /// <summary>The text of the comment.</summary>
        [Required]
        [Column("content", TypeName = "text")]
        public string Content { get; set; } = null!;

        /// <summary>When the comment was posted (UTC).</summary>
        [Required]
        [Column("created_at", TypeName = "datetime(3)")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>When the comment was last edited (UTC).</summary>
        [Required]
        [Column("updated_at", TypeName = "datetime(3)")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Relations

        /// <summary>The commented activity.</summary>
        [ForeignKey(nameof(ActivityId))]
        public Activity Activity { get; set; } = null!;

        /// <summary>The author of the comment.</summary>
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;
    }
}
