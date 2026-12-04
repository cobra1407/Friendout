using System.ComponentModel;

namespace Friendout.Mcp.Tools;

/// <summary>
/// A sub-activity as the AI client sends it (e.g. the restaurant after a hike).
/// Dates are ISO 8601 strings with an offset, converted to UTC by the tool.
/// </summary>
public record McpSubActivityInput(
    [property: Description("Name of the sub-activity, 191 characters at most (e.g. \"Dinner at the restaurant\").")]
    string Name,
    [property: Description("Start, ISO 8601 with an offset, e.g. 2026-12-05T19:00:00+01:00.")]
    string StartAt,
    [property: Description("End, ISO 8601 with an offset. Must be strictly after the start.")]
    string EndAt,
    [property: Description("Short plain-text description. Never invent details the user did not provide.")]
    string? Description = null,
    [property: Description("Estimated price per person for this sub-activity.")]
    double? Price = null,
    [property: Description("Postal address, only if the place differs from the main activity. At most one of address, mapLink or virtualUrl.")]
    string? Address = null,
    [property: Description("Google Maps link, only if the place differs from the main activity.")]
    string? MapLink = null,
    [property: Description("Invitation link, for an online sub-activity.")]
    string? VirtualUrl = null,
    [property: Description("Name of the online channel or room.")]
    string? ChannelName = null);
