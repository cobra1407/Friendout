using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Constants;

namespace friendout_backend.RequestModels.SubActivity;

public class CreateSubActivityRequest
{
    [MaxLength(ValidationLimits.MaxNameLength)]
    public string? Id { get; set; }

    [Required, MaxLength(ValidationLimits.MaxNameLength)]
    public string Name { get; set; } = null!;

    [Required]
    public string StartTime { get; set; } = null!;

    public string? EndTime { get; set; }

    public string? Description { get; set; }

    public double? Price { get; set; }

    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? Address { get; set; }

    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? MapLink { get; set; }

    [MaxLength(ValidationLimits.MaxLocalisationLength)]
    public string? VirtualUrl { get; set; }

    [MaxLength(ValidationLimits.MaxChannelNameLength)]
    public string? VirtualChannelName { get; set; }
}
