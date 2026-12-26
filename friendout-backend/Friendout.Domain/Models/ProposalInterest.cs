using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models;

/// <summary>
/// A user's first answer to a proposal: "I'm in" or "not this time". Only users who are
/// interested can give availabilities, which is why <see cref="ProposalAvailability"/> hangs
/// off this row rather than directly off the proposal.
/// </summary>
[Table("proposal_interests")]
public class ProposalInterest
{
    /// <summary>The identifier of the answer.</summary>
    [Key]
    [Column("id", TypeName = "varchar(191)")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>The identifier of the proposal.</summary>
    [Required]
    [Column("proposal_id", TypeName = "varchar(191)")]
    public string ProposalId { get; set; } = null!;

    /// <summary>The identifier of the user who answered.</summary>
    [Required]
    [Column("user_id", TypeName = "varchar(191)")]
    public string UserId { get; set; } = null!;

    /// <summary><c>true</c> when the user wants to take part, <c>false</c> when they declined.</summary>
    [Required]
    [Column("is_interested")]
    public bool IsInterested { get; set; }

    /// <summary>
    /// When the user explicitly sent their availabilities (UTC). <c>null</c> means "not answered
    /// yet", which must not be read as "free every day": an empty answer that was submitted
    /// ("I can't make any of these days") and no answer at all are different things.
    /// </summary>
    [Column("availability_submitted_at", TypeName = "datetime(3)")]
    public DateTime? AvailabilitySubmittedAt { get; set; }

    /// <summary>When the answer was created (UTC).</summary>
    [Required]
    [Column("created_at", TypeName = "datetime(3)")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When the answer was last changed (UTC).</summary>
    [Required]
    [Column("updated_at", TypeName = "datetime(3)")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Relations

    /// <summary>The proposal.</summary>
    [ForeignKey(nameof(ProposalId))]
    public Proposal Proposal { get; set; } = null!;

    /// <summary>The user who answered.</summary>
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    /// <summary>The days (and parts of days) on which the user is available.</summary>
    public ICollection<ProposalAvailability> Availabilities { get; set; } = new List<ProposalAvailability>();
}
