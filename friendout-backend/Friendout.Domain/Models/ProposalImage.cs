using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models;

/// <summary>
/// Links an uploaded <see cref="Image"/> to a proposal, with a position so the organizer
/// controls the order. The first image (lowest <see cref="SortOrder"/>) is the cover and
/// becomes the activity's image when the proposal is converted.
/// </summary>
[Table("proposal_images")]
public class ProposalImage
{
    /// <summary>The identifier of the link.</summary>
    [Key]
    [Column("id", TypeName = "varchar(191)")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>The identifier of the proposal.</summary>
    [Required]
    [Column("proposal_id", TypeName = "varchar(191)")]
    public string ProposalId { get; set; } = null!;

    /// <summary>The identifier of the image.</summary>
    [Required]
    [Column("image_id", TypeName = "varchar(191)")]
    public string ImageId { get; set; } = null!;

    /// <summary>The position of the image in the proposal, starting at 0.</summary>
    [Required]
    [Column("sort_order")]
    public int SortOrder { get; set; }

    // Relations

    /// <summary>The proposal.</summary>
    [ForeignKey(nameof(ProposalId))]
    public Proposal Proposal { get; set; } = null!;

    /// <summary>The image.</summary>
    [ForeignKey(nameof(ImageId))]
    public Image Image { get; set; } = null!;
}
