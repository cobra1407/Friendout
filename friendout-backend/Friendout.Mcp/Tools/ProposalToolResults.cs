namespace Friendout.Mcp.Tools;

/// <summary>
/// A proposal as the AI client receives it. Deliberately smaller than the web DTO: no image urls,
/// no avatars, only what is useful to talk about the proposal.
/// </summary>
/// <param name="Id">The proposal identifier.</param>
/// <param name="Title">The title.</param>
/// <param name="Description">The description.</param>
/// <param name="WindowStart">First day on which people can say they are available (yyyy-MM-dd).</param>
/// <param name="WindowEnd">Last day on which people can say they are available (yyyy-MM-dd).</param>
/// <param name="ResponseDeadlineUtc">After this moment (UTC) only the organizer can still answer.</param>
/// <param name="Location">The place, if any.</param>
/// <param name="Link">The external link (route, venue...), if any.</param>
/// <param name="Organizer">The name of the organizer.</param>
/// <param name="IsOrganizer">Whether the current user is the organizer.</param>
/// <param name="InterestedCount">How many people are interested.</param>
/// <param name="AnsweredCount">How many interested people gave their availabilities.</param>
/// <param name="MyInterest">The current user's answer: true, false, or null when they did not answer.</param>
/// <param name="MyAvailabilitiesGiven">Whether the current user already gave their availabilities.</param>
public record McpProposal(
    string Id,
    string Title,
    string Description,
    string WindowStart,
    string WindowEnd,
    DateTime ResponseDeadlineUtc,
    string? Location,
    string? Link,
    string Organizer,
    bool IsOrganizer,
    int InterestedCount,
    int AnsweredCount,
    bool? MyInterest,
    bool MyAvailabilitiesGiven);

/// <summary>A proposal in full, with who is interested and the current user's availabilities.</summary>
/// <param name="Proposal">The proposal summary.</param>
/// <param name="Participants">The interested people and whether they gave their availabilities.</param>
/// <param name="MyAvailabilities">The days the current user is available, if they answered.</param>
public record McpProposalDetails(
    McpProposal Proposal,
    List<McpProposalParticipant> Participants,
    List<McpProposalDay> MyAvailabilities);

/// <summary>An interested person.</summary>
/// <param name="Name">The name.</param>
/// <param name="GaveAvailabilities">Whether they gave their availabilities.</param>
public record McpProposalParticipant(string Name, bool GaveAvailabilities);

/// <summary>A day on which the current user is available.</summary>
/// <param name="Date">The day (yyyy-MM-dd).</param>
/// <param name="DayParts">WholeDay, or the parts of the day (Morning, Afternoon, Evening).</param>
public record McpProposalDay(string Date, string DayParts);

/// <summary>Confirmation returned after creating a proposal.</summary>
/// <param name="Id">The identifier of the new proposal.</param>
/// <param name="Title">The title.</param>
/// <param name="ResponseDeadlineUtc">The moment (UTC) after which participants can no longer answer.</param>
public record McpCreatedProposal(string Id, string Title, DateTime ResponseDeadlineUtc);

/// <summary>One of the best dates found for a proposal.</summary>
/// <param name="Date">The day (yyyy-MM-dd).</param>
/// <param name="DayParts">WholeDay, or the slot that suits the most people.</param>
/// <param name="AvailableCount">How many interested people can come on this slot.</param>
/// <param name="InterestedCount">How many people are interested.</param>
/// <param name="Available">Names of the people who can come.</param>
/// <param name="Unavailable">Names of the people who answered but cannot come.</param>
/// <param name="NotAnswered">Names of the interested people who have not given their availabilities yet.</param>
public record McpDateSuggestion(
    string Date,
    string DayParts,
    int AvailableCount,
    int InterestedCount,
    List<string> Available,
    List<string> Unavailable,
    List<string> NotAnswered);
