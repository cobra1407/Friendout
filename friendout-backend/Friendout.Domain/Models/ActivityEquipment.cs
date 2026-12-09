using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// Links an equipment to an activity that needs it.
    /// </summary>
    [Table("activity_equipments")]
    public class ActivityEquipment
    {
        /// <summary>The identifier of the record.</summary>
        [Key]
        [Column("id", TypeName = "varchar(191)")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>The identifier of the activity.</summary>
        [Required]
        [Column("activity_id", TypeName = "varchar(191)")]
        public string ActivityId { get; set; } = null!;

        /// <summary>The identifier of the equipment.</summary>
        [Required]
        [Column("equipment_id", TypeName = "varchar(191)")]
        public string EquipmentId { get; set; } = null!;

        /// <summary>Whether the equipment is mandatory.</summary>
        [Required]
        [Column("required")]
        public bool Required { get; set; } = false;

        /// <summary>How many of this equipment are needed.</summary>
        [Required]
        [Column("quantity")]
        public int Quantity { get; set; } = 1;

        /// <summary>When the record was created (UTC).</summary>
        [Required]
        [Column("created_at", TypeName = "datetime(3)")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>When the record was last updated (UTC).</summary>
        [Required]
        [Column("updated_at", TypeName = "datetime(3)")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Relations

        /// <summary>The activity needing the equipment.</summary>
        [ForeignKey(nameof(ActivityId))]
        public Activity Activity { get; set; } = null!;

        /// <summary>The needed equipment.</summary>
        [ForeignKey(nameof(EquipmentId))]
        public Equipment Equipment { get; set; } = null!;
    }
}
