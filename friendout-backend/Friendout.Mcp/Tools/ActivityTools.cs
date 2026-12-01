using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Friendout.Domain.DTOs.Activity;
using Friendout.Domain.Enums;
using Friendout.Domain.Enums.FilterEnums;
using Friendout.Infrastructure.Command.Participant;
using Friendout.Infrastructure.Interfaces;
using Friendout.Mcp.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Friendout.Mcp.Tools;

/// <summary>
/// MCP tools for activities. No business rule here: each tool converts its arguments, calls
/// the same service as the web API with the token owner's id, and shapes the answer.
/// </summary>
[McpServerToolType]
public partial class ActivityTools(IActivityService activityService, IParticipantService participantService)
{
    private const int MaxResults = 25;

    [McpServerTool(Name = "search_activities", ReadOnly = true)]
    [Authorize(Policy = McpAuthenticationDefaults.ReadActivitiesPolicy)]
    [Description("Searches activities. Returns upcoming activities unless includePast is true. Dates are in UTC.")]
    public async Task<List<McpActivity>> SearchActivities(
        ClaimsPrincipal user,
        [Description("Keyword looked up in the title and description.")] string? search = null,
        [Description("Also return past activities.")] bool includePast = false,
        [Description("Only activities created by the current user.")] bool onlyMine = false,
        [Description("Number of results to skip, for paging.")] int skip = 0,
        [Description("Number of results, 25 at most.")] int take = 10)
    {
        var filter = new ActivityFilterDto
        {
            Search = search?.Trim(),
            TimeFilter = includePast ? ActivityTimeFilter.All : ActivityTimeFilter.Upcoming,
            OnlyOwnActivity = onlyMine,
            Skip = Math.Max(skip, 0),
            Take = Math.Clamp(take, 1, MaxResults)
        };

        var result = await activityService.GetActivitiesAsync(GetUserId(user), filter);
        if (!result.IsSuccess)
            throw new McpException(result.ErrorMessage ?? "Search failed.");

        return result.Data!
            .Select(a => new McpActivity(
                a.Id,
                a.Title,
                a.Description,
                AsUtc(a.StartAt),
                a.EndAt is { } end ? AsUtc(end) : null,
                a.Localisation?.DisplayName,
                a.EstimatedPrice,
                a.NbConfirmedParticipants,
                a.MaxParticipants,
                a.CreatedBy))
            .ToList();
    }

    [McpServerTool(Name = "create_activity", ReadOnly = false, Destructive = false)]
    [Authorize(Policy = McpAuthenticationDefaults.CreateActivitiesPolicy)]
    [Description("Creates an activity on behalf of the current user. It is immediately visible to other users, " +
                 "so confirm the details with the user first. Give at most one of address, mapLink or virtualUrl.")]
    public async Task<McpCreatedActivity> CreateActivity(
        ClaimsPrincipal user,
        [Description("Title, 191 characters at most.")] string title,
        [Description("Description of the activity.")] string description,
        [Description("Start, ISO 8601 with an offset, e.g. 2026-12-05T19:00:00+01:00.")] string startAt,
        [Description("End, ISO 8601 with an offset.")] string endAt,
        [Description("Postal address.")] string? address = null,
        [Description("Google Maps link.")] string? mapLink = null,
        [Description("Invitation link for an online activity.")] string? virtualUrl = null,
        [Description("Name of the online channel or room.")] string? channelName = null,
        [Description("Estimated price per person.")] double? estimatedPrice = null,
        [Description("Maximum number of participants. Omit for no limit.")] int? maxParticipants = null,
        [Description("Names of the equipment participants should bring.")] List<string>? requiredEquipment = null)
    {
        var dto = new CreateActivityDto
        {
            Title = title.Trim(),
            Description = description.Trim(),
            StartAt = ParseDate(startAt, nameof(startAt)),
            EndAt = ParseDate(endAt, nameof(endAt)),
            Address = NullIfBlank(address),
            MapLink = NullIfBlank(mapLink),
            VirtualUrl = NullIfBlank(virtualUrl),
            ChannelName = NullIfBlank(channelName),
            EstimatedPrice = estimatedPrice,
            MaxParticipants = maxParticipants,
            RequiredEquipmentNames = requiredEquipment ?? []
        };

        var result = await activityService.CreateActivityAsync(dto, GetUserId(user));
        if (!result.IsSuccess)
            throw new McpException(result.ErrorMessage ?? "Creation failed.");

        var created = result.Data!;
        return new McpCreatedActivity(
            created.Id,
            created.Title,
            AsUtc(created.StartAt),
            created.EndAt is { } end ? AsUtc(end) : null);
    }

    [McpServerTool(Name = "join_activity", ReadOnly = false, Destructive = false, Idempotent = true)]
    [Authorize(Policy = McpAuthenticationDefaults.JoinActivitiesPolicy)]
    [Description("Sets the current user's participation in an activity that has not started yet.")]
    public async Task<McpParticipationResult> JoinActivity(
        ClaimsPrincipal user,
        [Description("Activity id, as returned by search_activities.")] string activityId,
        [Description("Participating, Maybe or NotParticipating.")] string status = nameof(ParticipationStatus.Participating))
    {
        // Enum.TryParse also accepts numbers such as "7", hence the IsDefined check.
        if (!Enum.TryParse<ParticipationStatus>(status, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            throw new McpException("status must be Participating, Maybe or NotParticipating.");

        var command = new UpdateParticipationCommand { ActivityId = activityId, Status = parsed };

        var result = await participantService.SaveParticipationAsync(command, GetUserId(user));
        if (!result.IsSuccess)
            throw new McpException(result.ErrorMessage ?? "Participation failed.");

        return new McpParticipationResult(activityId, parsed.ToString());
    }

    private static string GetUserId(ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? throw new McpException("User not authenticated.");

    /// <summary>
    /// An offset is mandatory: without it, "19:00" would be read in the server's time zone
    /// (UTC in Docker) and the activity would be shifted.
    /// </summary>
    private static DateTime ParseDate(string value, string parameterName)
    {
        if (!OffsetSuffix().IsMatch(value) ||
            !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new McpException($"{parameterName} must be ISO 8601 with an offset, e.g. 2026-12-05T19:00:00+01:00.");

        return date.UtcDateTime;
    }

    // The database stores UTC but returns dates without that information.
    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex(@"T.*(Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex OffsetSuffix();
}
