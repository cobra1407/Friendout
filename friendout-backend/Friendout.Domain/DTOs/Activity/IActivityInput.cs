using Friendout.Domain.DTOs.SubActivity;

namespace Friendout.Domain.DTOs.Activity;

/// <summary>
/// Fields shared by activity creation and update, so both are validated by the same rules.
/// </summary>
public interface IActivityInput
{
    string Title { get; }
    string Description { get; }
    DateTime StartAt { get; }
    DateTime EndAt { get; }
    string? Address { get; }
    string? MapLink { get; }
    string? VirtualUrl { get; }
    string? ChannelName { get; }
    double? EstimatedPrice { get; }
    int? MaxParticipants { get; }
    List<string> RequiredEquipmentNames { get; }
    List<CreateSubActivityDto> SubActivities { get; }
}
