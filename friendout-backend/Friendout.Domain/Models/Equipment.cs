using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// A piece of equipment that can be required by activities and brought by users.
    /// </summary>
    [Table("equipment")]
    public class Equipment
    {
        /// <summary>The equipment identifier.</summary>
        [Key]
        [Column("id", TypeName = "varchar(191)")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>The equipment name.</summary>
        [Required]
        [Column("name", TypeName = "varchar(191)")]
        public string Name { get; set; } = null!;

        /// <summary>An optional description.</summary>
        [Column("description", TypeName = "text")]
        public string? Description { get; set; }
        
        
        // Relations

        /// <summary>The users' choices to bring this equipment.</summary>
        public ICollection<UserEquipment> UserEquipments { get; set; } = new List<UserEquipment>();

        /// <summary>The activities requiring this equipment.</summary>
        public ICollection<ActivityEquipment> ActivityEquipments { get; set; } = new List<ActivityEquipment>();
    }
}
