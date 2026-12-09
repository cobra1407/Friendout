using Friendout.Domain.DTOs.Activity;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.DTOs.SubActivity;

namespace Friendout.Mcp.Tools;

/// <summary>Requested changes. A null value means "leave as it is".</summary>
public record ActivityChanges
{
    /// <summary>The new title.</summary>
    public string? Title { get; init; }
    /// <summary>The new description.</summary>
    public string? Description { get; init; }
    /// <summary>The new start date and time.</summary>
    public DateTime? StartAt { get; init; }
    /// <summary>The new end date and time.</summary>
    public DateTime? EndAt { get; init; }
    /// <summary>The new postal address; replaces the whole location.</summary>
    public string? Address { get; init; }
    /// <summary>The new map link; replaces the whole location.</summary>
    public string? MapLink { get; init; }
    /// <summary>The new online invitation link; replaces the whole location.</summary>
    public string? VirtualUrl { get; init; }
    /// <summary>The new Discord channel name.</summary>
    public string? ChannelName { get; init; }
    /// <summary>The new estimated price per person.</summary>
    public double? EstimatedPrice { get; init; }
    /// <summary>Whether to remove the estimated price.</summary>
    public bool RemoveEstimatedPrice { get; init; }
    /// <summary>The new participant limit.</summary>
    public int? MaxParticipants { get; init; }
    /// <summary>Whether to remove the participant limit.</summary>
    public bool RemoveMaxParticipants { get; init; }
    /// <summary>The new equipment list; replaces the current one.</summary>
    public List<string>? RequiredEquipment { get; init; }

    /// <summary>New sub-activities, added after the existing ones (which are never removed).</summary>
    public List<CreateSubActivityDto>? AddedSubActivities { get; init; }
}

/// <summary>
/// The service update replaces the whole activity: whatever is missing from the DTO is erased
/// (sub-activities and equipment included). This turns a partial change into a complete DTO
/// built from the current activity.
/// </summary>
public static class ActivityUpdateMapper
{
    /// <summary>Builds the complete update DTO by applying the requested changes to the current activity.</summary>
    /// <param name="current">The activity as it is now.</param>
    /// <param name="changes">The changes requested by the AI client.</param>
    /// <returns>A complete DTO that can be passed to the activity service.</returns>
    public static UpdateActivityDto ToUpdateDto(ActivityDetailsDto current, ActivityChanges changes)
    {
        var location = current.Localisation;
        // Giving any of the three replaces the whole location (empty strings remove it).
        var replaceLocation = changes.Address is not null ||
                              changes.MapLink is not null ||
                              changes.VirtualUrl is not null;

        return new UpdateActivityDto
        {
            Id = current.Id,
            Title = changes.Title?.Trim() ?? current.Title,
            Description = changes.Description?.Trim() ?? current.Description,
            StartAt = changes.StartAt ?? current.StartAt,
            EndAt = changes.EndAt ?? current.EndAt ?? changes.StartAt ?? current.StartAt,
            Address = replaceLocation ? NullIfBlank(changes.Address) : location?.Address,
            MapLink = replaceLocation ? NullIfBlank(changes.MapLink) : location?.MapLink,
            VirtualUrl = replaceLocation ? NullIfBlank(changes.VirtualUrl) : location?.VirtualUrl,
            ChannelName = replaceLocation
                ? NullIfBlank(changes.ChannelName)
                : changes.ChannelName ?? location?.ChannelName,
            EstimatedPrice = changes.RemoveEstimatedPrice
                ? null
                : changes.EstimatedPrice ?? current.EstimatedPrice,
            MaxParticipants = changes.RemoveMaxParticipants
                ? null
                : changes.MaxParticipants ?? current.MaxParticipants,
            RequiredEquipmentNames = changes.RequiredEquipment
                                     ?? current.RequiredEquipments.Select(e => e.Name).ToList(),
            // Existing ones keep their id (the service updates them in place); new ones have no id,
            // so the service creates them.
            SubActivities = current.SubActivities
                .Select(sub => KeepSubActivity(sub, location))
                .Concat(changes.AddedSubActivities ?? [])
                .ToList()
            // ActivityImage stays null and RemoveImage false: the image is kept.
        };
    }

    private static CreateSubActivityDto KeepSubActivity(SubActivityDetailsDto sub, LocalisationDto? mainLocation)
    {
        // A sub-activity without its own location shares the main one. Sending no location
        // keeps that link, so it still follows the main location if that one changes.
        var own = IsSameLocation(sub.Localisation, mainLocation) ? null : sub.Localisation;

        return new CreateSubActivityDto
        {
            Id = sub.Id,
            Name = sub.Name,
            StartTime = sub.StartTime,
            EndTime = sub.EndTime,
            Description = sub.Description,
            Price = sub.Price,
            Address = own?.Address,
            MapLink = own?.MapLink,
            VirtualUrl = own?.VirtualUrl,
            ChannelName = own?.ChannelName
        };
    }

    private static bool IsSameLocation(LocalisationDto? a, LocalisationDto? b)
        => a is not null && b is not null &&
           a.Type == b.Type &&
           a.Address == b.Address &&
           a.MapLink == b.MapLink &&
           a.VirtualUrl == b.VirtualUrl &&
           a.ChannelName == b.ChannelName;

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
