using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Constants;

namespace friendout_backend.RequestModels.Proposal;

/// <summary>
/// Request model for creating a proposal (multipart/form-data) in the API layer. It holds the
/// ASP.NET Core specific types such as <see cref="IFormFile"/>; the business rules (limits,
/// dates, URLs) are checked by the service so the MCP server gets them too.
/// </summary>
public class CreateProposalRequest
{
    /// <summary>Title of the proposed activity.</summary>
    [Required, MaxLength(ValidationLimits.MaxNameLength)]
    public string Title { get; set; } = null!;

    /// <summary>Optional description of the proposed activity.</summary>
    public string? Description { get; set; }

    /// <summary>First day (inclusive) on which people can say they are available (yyyy-MM-dd).</summary>
    [Required]
    public DateOnly WindowStart { get; set; }

    /// <summary>Last day (inclusive) on which people can say they are available (yyyy-MM-dd).</summary>
    [Required]
    public DateOnly WindowEnd { get; set; }

    /// <summary>Optional days of the window to rule out (yyyy-MM-dd), sent as a repeated field.</summary>
    public List<DateOnly>? ExcludedDays { get; set; }

    /// <summary>
    /// Optional moment after which participants can no longer answer. Defaults to two weeks from
    /// now (never after the end of the window); at most 30 days from now.
    /// </summary>
    public DateTime? ResponseDeadline { get; set; }

    /// <summary>Optional external link (Komoot route, venue website...). http(s) only.</summary>
    [MaxLength(ValidationLimits.MaxProposalLinkLength)]
    public string? LinkUrl { get; set; }

    /// <summary>Optional postal address.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? Address { get; set; }

    /// <summary>Optional map link.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? MapLink { get; set; }

    /// <summary>Optional online meeting link.</summary>
    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? VirtualUrl { get; set; }

    /// <summary>Optional name of the online channel or room (virtual place only).</summary>
    [MaxLength(ValidationLimits.MaxChannelNameLength)]
    public string? ChannelName { get; set; }

    /// <summary>Optional pictures, in display order (at most <see cref="ValidationLimits.MaxProposalImages"/>).</summary>
    public List<IFormFile>? Images { get; set; }
}
