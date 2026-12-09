using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// An achievement that users can unlock.
    /// </summary>
    [Table("achievements")]
    public class Achievement
    {
        /// <summary>The achievement identifier.</summary>
        [Key]
        [Column("id")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>A unique code identifying the achievement in the application.</summary>
        [Required]
        [Column("code")]
        [MaxLength(191)]
        public string Code { get; set; } = null!;

        /// <summary>The name shown to users.</summary>
        [Required]
        [Column("name")]
        [MaxLength(191)]
        public string Name { get; set; } = null!;

        /// <summary>The icon shown next to the achievement.</summary>
        [Column("icon")]
        [MaxLength(191)]
        public string? Icon { get; set; }

        /// <summary>What the user has to do to unlock the achievement.</summary>
        [Required]
        [Column("description", TypeName = "text")]
        [MaxLength(500)]
        public string Description { get; set; } = null!;

        // Relations

        /// <summary>The users who unlocked this achievement.</summary>
        public ICollection<UserAchievement> UserAchievements { get; set; } = new List<UserAchievement>();
    }
}
