using Friendout.Domain.DTOs.Activity;

namespace Friendout.Mcp.Tools;

/// <summary>
/// Turns the web details of an activity into what the AI client receives. Dates get their UTC kind
/// back (the database stores UTC but returns them without that information) and sub-activities
/// are sorted by start time.
/// </summary>
public static class ActivityDetailsMapper
{
    /// <summary>Converts the web details of an activity to the MCP representation.</summary>
    /// <param name="details">The activity details returned by the service.</param>
    /// <returns>The details as the AI client receives them.</returns>
    public static McpActivityDetails ToMcp(ActivityDetailsDto details)
        => new(
            details.Id,
            details.Title,
            details.Description,
            AsUtc(details.StartAt),
            details.EndAt is { } end ? AsUtc(end) : null,
            details.Localisation?.DisplayName,
            details.EstimatedPrice,
            details.MaxParticipants,
            details.CreatedBy,
            details.RequiredEquipments.Select(e => e.Name).ToList(),
            details.SubActivities
                .OrderBy(sub => sub.StartTime)
                .Select(sub => new McpSubActivity(
                    sub.Id,
                    sub.Name,
                    AsUtc(sub.StartTime),
                    AsUtc(sub.EndTime),
                    sub.Description,
                    sub.Price,
                    sub.Localisation?.DisplayName))
                .ToList());

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
