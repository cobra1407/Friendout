using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Friendout.Domain.Enums;

namespace Friendout.Domain.Models;

/// <summary>
/// An idea of activity without a date ("anyone up for bowling this month?"). People interested
/// give their availabilities over a window of days, and the organizer then turns the proposal
/// into a real <see cref="Activity"/> on the best date.
/// </summary>
[Table("proposals")]
public class Proposal
{
    /// <summary>The identifier of the proposal.</summary>
    [Key]
    [Column("id", TypeName = "varchar(191)")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>The title of the proposed activity.</summary>
    [Required]
    [Column("title", TypeName = "varchar(191)")]
    public string Title { get; set; } = null!;

    /// <summary>The description of the proposed activity.</summary>
    [Required]
    [Column("description", TypeName = "text")]
    public string Description { get; set; } = null!;

    /// <summary>First day (inclusive) on which people can say they are available.</summary>
    [Required]
    [Column("window_start", TypeName = "date")]
    public DateOnly WindowStart { get; set; }

    /// <summary>Last day (inclusive) on which people can say they are available.</summary>
    [Required]
    [Column("window_end", TypeName = "date")]
    public DateOnly WindowEnd { get; set; }

    /// <summary>
    /// Moment (UTC) after which participants can no longer answer. Always set: given by the organizer
    /// or defaulted by the service (see <c>ProposalPolicy</c>). The organizer can still answer and confirm
    /// a date during the grace period that follows, until the proposal expires.
    /// </summary>
    [Required]
    [Column("response_deadline", TypeName = "datetime(3)")]
    public DateTime ResponseDeadline { get; set; }

    /// <summary>Where the proposal stands in its lifecycle.</summary>
    [Required]
    [Column("status")]
    public ProposalStatus Status { get; set; } = ProposalStatus.Open;

    /// <summary>The identifier of the organizer, who proposed the activity.</summary>
    [Required]
    [Column("created_by", TypeName = "varchar(191)")]
    public string CreatedBy { get; set; } = null!;

    /// <summary>The identifier of the activity this proposal became, once <see cref="ProposalStatus.Converted"/>.</summary>
    [Column("converted_activity_id", TypeName = "varchar(191)")]
    public string? ConvertedActivityId { get; set; }

    /// <summary>
    /// Optional external link that gives a taste of the idea: a Komoot or AllTrails route,
    /// the website of the venue... Only http(s) URLs are accepted (checked by the validator).
    /// </summary>
    [Column("link_url", TypeName = "varchar(500)")]
    public string? LinkUrl { get; set; }

    /// <summary>The identifier of the optional place of the activity.</summary>
    [Column("localisation_id", TypeName = "varchar(191)")]
    public string? LocalisationId { get; set; }

    /// <summary>When the proposal was created (UTC).</summary>
    [Required]
    [Column("created_at", TypeName = "datetime(3)")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When the proposal was last changed (UTC).</summary>
    [Required]
    [Column("updated_at", TypeName = "datetime(3)")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Relations

    /// <summary>The organizer.</summary>
    [ForeignKey(nameof(CreatedBy))]
    public User Creator { get; set; } = null!;

    /// <summary>The activity created from this proposal, if any.</summary>
    [ForeignKey(nameof(ConvertedActivityId))]
    public Activity? ConvertedActivity { get; set; }

    /// <summary>
    /// The optional place of the activity. Copied (not shared) into the activity on conversion,
    /// where a place is mandatory.
    /// </summary>
    [ForeignKey(nameof(LocalisationId))]
    public Localisation? Localisation { get; set; }

    /// <summary>The answers of the users: interested or not, and their availabilities.</summary>
    public ICollection<ProposalInterest> Interests { get; set; } = new List<ProposalInterest>();

    /// <summary>The pictures that illustrate the idea, in display order.</summary>
    public ICollection<ProposalImage> Images { get; set; } = new List<ProposalImage>();

    /// <summary>The days of the window that the organizer ruled out.</summary>
    public ICollection<ProposalExcludedDay> ExcludedDays { get; set; } = new List<ProposalExcludedDay>();
}
