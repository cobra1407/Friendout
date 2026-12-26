using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Constants;
using Friendout.Domain.Models;

namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// DTO used to create a new proposal. Independent of the web layer.
/// </summary>
public class CreateProposalDto : IProposalInput
{
    /// <summary>The title of the proposed activity.</summary>
    [Required, MaxLength(ValidationLimits.MaxNameLength)]
    public string Title { get; set; } = null!;

    /// <summary>The description of the proposed activity. Optional: empty when the organizer gave none.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>First day (inclusive) on which people can say they are available.</summary>
    [Required]
    public DateOnly WindowStart { get; set; }

    /// <summary>Last day (inclusive) on which people can say they are available.</summary>
    [Required]
    public DateOnly WindowEnd { get; set; }

    /// <summary>Days of the window the organizer rules out (e.g. "all week except Tuesday"). Each must be inside the window.</summary>
    public List<DateOnly> ExcludedDays { get; set; } = new();

    /// <summary>Optional moment (UTC) after which no more answers are expected.</summary>
    public DateTime? ResponseDeadline { get; set; }

    /// <summary>Optional external link (Komoot route, venue website...). http(s) only.</summary>
    [MaxLength(ValidationLimits.MaxProposalLinkLength)]
    public string? LinkUrl { get; set; }

    /// <summary>Optional postal address of the activity.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? Address { get; set; }

    /// <summary>Optional map link of the activity.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? MapLink { get; set; }

    /// <summary>Optional online meeting link of the activity.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? VirtualUrl { get; set; }

    /// <summary>Optional name of the online channel or room.</summary>
    [MaxLength(ValidationLimits.MaxChannelNameLength)]
    public string? ChannelName { get; set; }

    /// <summary>The pictures illustrating the idea, in display order. At most <see cref="ValidationLimits.MaxProposalImages"/>.</summary>
    public List<FileUpload> Images { get; set; } = new();
}
