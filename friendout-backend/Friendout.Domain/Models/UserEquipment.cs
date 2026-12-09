using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// States that a user brings a given quantity of an equipment to an activity.
    /// </summary>
    [Table("user_equipment")]
    public class UserEquipment
    {
        /// <summary>The identifier of the user bringing the equipment.</summary>
        [Required]
        [Column("user_id")]
        [MaxLength(191)]
        public string UserId { get; set; } = null!;

        /// <summary>The identifier of the equipment.</summary>
        [Required]
        [Column("equipment_id")]
        [MaxLength(191)]
        public string EquipmentId { get; set; } = null!;

        /// <summary>The identifier of the activity the equipment is brought to.</summary>
        [Required]
        [Column("activity_id", TypeName = "varchar(191)")]
        public string ActivityId { get; set; } = null!;

        /// <summary>How many of this equipment the user brings.</summary>
        [Required]
        [Column("quantity")]
        public int Quantity { get; set; } = 1;

        // Navigation properties

        /// <summary>The user bringing the equipment.</summary>
        [ForeignKey("UserId")]
        public User User { get; set; } = null!;

        /// <summary>The equipment being brought.</summary>
        [ForeignKey("EquipmentId")]
        public Equipment Equipment { get; set; } = null!;

        /// <summary>The activity the equipment is brought to.</summary>
        [ForeignKey("ActivityId")]
        public Activity Activity { get; set; } = null!;
    }
}
