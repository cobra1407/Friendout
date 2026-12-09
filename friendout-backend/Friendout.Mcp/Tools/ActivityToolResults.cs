namespace Friendout.Mcp.Tools;

/// <summary>
/// What the AI client receives. Deliberately smaller than the web DTOs: only what is useful.
/// </summary>
/// <param name="Id">The activity identifier.</param>
/// <param name="Title">The activity title.</param>
/// <param name="Description">The activity description.</param>
/// <param name="StartAtUtc">The start date and time, in UTC.</param>
/// <param name="EndAtUtc">The end date and time, in UTC, if any.</param>
/// <param name="Location">The location, if any.</param>
/// <param name="EstimatedPrice">The estimated price per person, if any.</param>
/// <param name="ConfirmedParticipants">The number of confirmed participants.</param>
/// <param name="MaxParticipants">The participant limit, if any.</param>
/// <param name="Organizer">The name of the organizer.</param>
public record McpActivity(
    string Id,
    string Title,
    string Description,
    DateTime StartAtUtc,
    DateTime? EndAtUtc,
    string? Location,
    double? EstimatedPrice,
    int ConfirmedParticipants,
    int? MaxParticipants,
    string? Organizer);

/// <summary>
/// One activity in full, as needed before changing it: equipment and sub-activities (with their ids)
/// are not part of <see cref="McpActivity"/>. Participants, comments and the share link are left out
/// on purpose: they are other people's data (or a secret) and the AI has no use for them.
/// </summary>
/// <param name="Id">The activity identifier.</param>
/// <param name="Title">The activity title.</param>
/// <param name="Description">The activity description.</param>
/// <param name="StartAtUtc">The start date and time, in UTC.</param>
/// <param name="EndAtUtc">The end date and time, in UTC, if any.</param>
/// <param name="Location">The location, if any.</param>
/// <param name="EstimatedPrice">The estimated price per person, if any.</param>
/// <param name="MaxParticipants">The participant limit, if any.</param>
/// <param name="Organizer">The name of the organizer.</param>
/// <param name="RequiredEquipment">The equipment participants must bring.</param>
/// <param name="SubActivities">The sub-activities, with their ids.</param>
public record McpActivityDetails(
    string Id,
    string Title,
    string Description,
    DateTime StartAtUtc,
    DateTime? EndAtUtc,
    string? Location,
    double? EstimatedPrice,
    int? MaxParticipants,
    string? Organizer,
    List<string> RequiredEquipment,
    List<McpSubActivity> SubActivities);

/// <summary>A sub-activity of an activity, with its id so it can be targeted by an update.</summary>
/// <param name="Id">The sub-activity identifier.</param>
/// <param name="Name">The sub-activity name.</param>
/// <param name="StartAtUtc">The start date and time, in UTC.</param>
/// <param name="EndAtUtc">The end date and time, in UTC.</param>
/// <param name="Description">An optional description.</param>
/// <param name="Price">An optional price.</param>
/// <param name="Location">An optional location.</param>
public record McpSubActivity(
    string Id,
    string Name,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string? Description,
    double? Price,
    string? Location);

/// <summary>Confirmation returned after an activity was created.</summary>
/// <param name="Id">The identifier of the new activity.</param>
/// <param name="Title">The activity title.</param>
/// <param name="StartAtUtc">The start date and time, in UTC.</param>
/// <param name="EndAtUtc">The end date and time, in UTC, if any.</param>
public record McpCreatedActivity(string Id, string Title, DateTime StartAtUtc, DateTime? EndAtUtc);

/// <summary>Outcome of a request to join an activity.</summary>
/// <param name="ActivityId">The activity identifier.</param>
/// <param name="Status">The resulting participation status.</param>
public record McpParticipationResult(string ActivityId, string Status);
