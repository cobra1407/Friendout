using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Friendout.Domain.Enums;

namespace Friendout.Domain.Models;

/// <summary>
/// One day on which an interested user is available. A day without a row means "not available",
/// so only the days the user ticked are stored.
/// </summary>
[Table("proposal_availabilities")]
public class ProposalAvailability
{
    /// <summary>The identifier of the availability.</summary>
    [Key]
    [Column("id", TypeName = "varchar(191)")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>The identifier of the interested user's answer this availability belongs to.</summary>
    [Required]
    [Column("interest_id", TypeName = "varchar(191)")]
    public string InterestId { get; set; } = null!;

    /// <summary>The day (no time, no time zone) the user is available.</summary>
    [Required]
    [Column("date", TypeName = "date")]
    public DateOnly Date { get; set; }

    /// <summary>
    /// The parts of the day the user is available. <see cref="DayPart.WholeDay"/> by default;
    /// a subset (e.g. <see cref="DayPart.Evening"/>) when the user restricted their answer.
    /// Never <see cref="DayPart.None"/>: to remove a day, delete the row.
    /// </summary>
    [Required]
    [Column("day_parts")]
    public DayPart DayParts { get; set; } = DayPart.WholeDay;

    // Relations

    /// <summary>The interested user's answer.</summary>
    [ForeignKey(nameof(InterestId))]
    public ProposalInterest Interest { get; set; } = null!;
}
