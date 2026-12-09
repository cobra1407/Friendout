using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Friendout.Domain.Enums;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// An OAuth account (Discord, Google...) linked to a user. A user can have several.
    /// </summary>
    [Table("accounts")]
    public class Account
    {
        /// <summary>The account identifier.</summary>
        [Key]
        [Column("id")]
        [MaxLength(191)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>The identifier of the user owning the account.</summary>
        [Required]
        [Column("user_id")]
        [MaxLength(191)]
        public string UserId { get; set; } = null!;

        /// <summary>The OAuth provider.</summary>
        [Required]
        [Column("provider")]
        [MaxLength(191)]
        public ProviderEnum Provider { get; set; }

        /// <summary>The identifier of the account on the provider.</summary>
        [Required]
        [Column("provider_account_id")]
        [MaxLength(191)]
        public string ProviderAccountId { get; set; } = null!;

        /// <summary>The user owning the account.</summary>
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;
    }
}
