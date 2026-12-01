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

public record McpCreatedActivity(string Id, string Title, DateTime StartAtUtc, DateTime? EndAtUtc);

public record McpParticipationResult(string ActivityId, string Status);
