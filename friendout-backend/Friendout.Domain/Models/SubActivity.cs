using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// A step or moment of an activity (e.g. the restaurant after a hike), with its own time, place and price.
    /// </summary>
    [Table("sub_activities")]
    public class SubActivity
    {
        /// <summary>The sub-activity identifier.</summary>
        [Key]
        [Column("id")]
        [MaxLength(191)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>The sub-activity name.</summary>
        [Required]
        [Column("name")]
        [MaxLength(191)]
        public string Name { get; set; } = null!;

        /// <summary>Where the sub-activity takes place.</summary>
        [ForeignKey(nameof(LocalisationId))]
        public required Localisation Localisation { get; set; }

        /// <summary>The identifier of the location.</summary>
        [Column("localisation_id", TypeName = "varchar(191)")]
        public string? LocalisationId { get; set; }

        /// <summary>When the sub-activity starts (UTC).</summary>
        [Required]
        [Column("start_time", TypeName = "datetime(3)")]
        public DateTime StartTime { get; set; }

        /// <summary>When the sub-activity ends (UTC).</summary>
        [Required]
        [Column("end_time", TypeName = "datetime(3)")]
        public DateTime EndTime { get; set; }

        /// <summary>An optional description.</summary>
        [Column("description", TypeName = "text")]
        public string? Description { get; set; }

        /// <summary>The price per person, if any.</summary>
        [Column("price")]
        public double? Price { get; set; }

        /// <summary>The identifier of the parent activity.</summary>
        [Required]
        [Column("activity_id")]
        [MaxLength(191)]
        public string ActivityId { get; set; } = null!;

        /// <summary>When the sub-activity was created (UTC).</summary>
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>When the sub-activity was last updated (UTC).</summary>
        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Relations

        /// <summary>The parent activity.</summary>
        [ForeignKey("ActivityId")]
        public Activity Activity { get; set; } = null!;

        /// <summary>The users' answers for this sub-activity.</summary>
        public ICollection<UserParticipation> UserParticipations { get; set; }
            = new List<UserParticipation>();
    }
}
