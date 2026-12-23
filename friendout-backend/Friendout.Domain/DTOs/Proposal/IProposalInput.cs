namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// Fields shared by proposal creation and update, so both are validated by the same rules.
/// </summary>
public interface IProposalInput
{
    string Title { get; }
    string Description { get; }
    DateOnly WindowStart { get; }
    DateOnly WindowEnd { get; }
    List<DateOnly> ExcludedDays { get; }
    DateTime? ResponseDeadline { get; }
    string? LinkUrl { get; }
    string? Address { get; }
    string? MapLink { get; }
    string? VirtualUrl { get; }
    string? ChannelName { get; }
}
