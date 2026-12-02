namespace Friendout.Mcp.Tools;

/// <summary>
/// What the AI client receives. Deliberately smaller than the web DTOs: only what is useful.
/// </summary>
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

public record McpSubActivity(
    string Id,
    string Name,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string? Description,
    double? Price,
    string? Location);

public record McpCreatedActivity(string Id, string Title, DateTime StartAtUtc, DateTime? EndAtUtc);

public record McpParticipationResult(string ActivityId, string Status);
