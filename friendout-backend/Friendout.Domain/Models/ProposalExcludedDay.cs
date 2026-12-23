using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models;

/// <summary>
/// A day inside the window of a proposal that the organizer ruled out ("the whole week except
/// Tuesday"). Nobody can say they are available on such a day, so it never becomes a date.
/// </summary>
[Table("proposal_excluded_days")]
public class ProposalExcludedDay
{
    /// <summary>The identifier of the excluded day.</summary>
    [Key]
    [Column("id", TypeName = "varchar(191)")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>The identifier of the proposal.</summary>
    [Required]
    [Column("proposal_id", TypeName = "varchar(191)")]
    public string ProposalId { get; set; } = null!;

    /// <summary>The excluded day (no time, no time zone). Always inside the proposal's window.</summary>
    [Required]
    [Column("date", TypeName = "date")]
    public DateOnly Date { get; set; }

    // Relations

    /// <summary>The proposal.</summary>
    [ForeignKey(nameof(ProposalId))]
    public Proposal Proposal { get; set; } = null!;
}
