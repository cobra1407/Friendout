using System;
using System.Collections.Generic;
using System.Linq;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;

namespace Friendout.Infrastructure.Utils;

/// <summary>
/// Finds the best dates for a proposal from the availabilities of the interested people. Pure
/// computation with no database access, so the rules are easy to test.
/// </summary>
/// <remarks>
/// Rules:
/// <list type="bullet">
/// <item>The organizer must be available: without them there is no activity. If they have not
/// given their availabilities yet, there is no suggestion.</item>
/// <item>A day is judged by its best slot (morning, afternoon or evening): two people who are
/// only free on different parts of the same day do not count as meeting that day.</item>
/// <item>At least <see cref="MinAvailableParticipants"/> people must be able to come.</item>
/// <item>Ranking: most people available, then most people free the whole day (more flexible),
/// then the earliest date.</item>
/// <item>People who have not answered are never counted as available, but are listed as pending.</item>
/// </list>
/// </remarks>
public static class ProposalDateFinder
{
    /// <summary>How many dates are suggested to the organizer.</summary>
    public const int MaxSuggestions = 3;

    /// <summary>A date needs at least this many available people (the organizer plus one other).</summary>
    public const int MinAvailableParticipants = 2;

    private static readonly DayPart[] Slots = [DayPart.Morning, DayPart.Afternoon, DayPart.Evening];

    /// <summary>An interested person and what they said, as the finder needs it.</summary>
    /// <param name="UserId">The user identifier.</param>
    /// <param name="Username">The name shown in the suggestions.</param>
    /// <param name="IsOrganizer">Whether this person organizes the proposal.</param>
    /// <param name="HasSubmitted">Whether they gave their availabilities (an empty answer counts).</param>
    /// <param name="Availabilities">The parts of the day they are free, by day. Days left out mean not available.</param>
    public sealed record Participant(
        string UserId,
        string Username,
        bool IsOrganizer,
        bool HasSubmitted,
        IReadOnlyDictionary<DateOnly, DayPart> Availabilities);

    /// <summary>
    /// Returns up to <see cref="MaxSuggestions"/> dates, best first.
    /// </summary>
    /// <param name="windowStart">First day of the proposal's window.</param>
    /// <param name="windowEnd">Last day of the proposal's window.</param>
    /// <param name="participants">The interested people, the organizer included.</param>
    /// <param name="today">Today's date: days before it are never suggested.</param>
    /// <returns>The best dates, possibly none.</returns>
    public static List<ProposalDateSuggestionDto> FindBestDates(
        DateOnly windowStart,
        DateOnly windowEnd,
        IReadOnlyCollection<Participant> participants,
        DateOnly today)
    {
        var organizer = participants.FirstOrDefault(p => p.IsOrganizer);
        if (organizer is null || !organizer.HasSubmitted)
            return [];

        var pending = participants.Where(p => !p.HasSubmitted).Select(p => p.Username).ToList();
        var candidates = new List<(ProposalDateSuggestionDto Suggestion, int WholeDayCount)>();

        var first = windowStart > today ? windowStart : today;
        for (var date = first; date <= windowEnd; date = date.AddDays(1))
        {
            var organizerParts = PartsOn(organizer, date);
            if (organizerParts == DayPart.None)
                continue;

            var best = BestSlotGroup(date, organizerParts, participants);
            if (best is null || best.Value.People.Count < MinAvailableParticipants)
                continue;

            var (parts, people) = best.Value;
            var availableIds = people.Select(p => p.UserId).ToHashSet();

            candidates.Add((new ProposalDateSuggestionDto
            {
                Date = date,
                DayParts = parts,
                AvailableCount = people.Count,
                InterestedCount = participants.Count,
                AvailableUsernames = people.Select(p => p.Username).ToList(),
                UnavailableUsernames = participants
                    .Where(p => p.HasSubmitted && !availableIds.Contains(p.UserId))
                    .Select(p => p.Username)
                    .ToList(),
                PendingUsernames = pending
            }, people.Count(p => PartsOn(p, date) == DayPart.WholeDay)));
        }

        return candidates
            .OrderByDescending(c => c.Suggestion.AvailableCount)
            .ThenByDescending(c => c.WholeDayCount)
            .ThenBy(c => c.Suggestion.Date)
            .Take(MaxSuggestions)
            .Select(c => c.Suggestion)
            .ToList();
    }

    /// <summary>
    /// Finds, for one day, the slot(s) where the most people can come with the organizer.
    /// Slots that gather exactly the same people are merged (everyone free all day gives a whole
    /// day); between different groups of the same size, the one covering more slots wins.
    /// </summary>
    private static (DayPart Parts, List<Participant> People)? BestSlotGroup(
        DateOnly date, DayPart organizerParts, IReadOnlyCollection<Participant> participants)
    {
        var perSlot = Slots
            .Where(slot => organizerParts.HasFlag(slot))
            .Select(slot => (Slot: slot, People: participants
                .Where(p => p.HasSubmitted && PartsOn(p, date).HasFlag(slot))
                .ToList()))
            .ToList();

        if (perSlot.Count == 0)
            return null;

        var max = perSlot.Max(s => s.People.Count);

        var groups = perSlot
            .Where(s => s.People.Count == max)
            .GroupBy(s => string.Join('|', s.People.Select(p => p.UserId).OrderBy(id => id, StringComparer.Ordinal)))
            .Select(g => (
                Parts: g.Aggregate(DayPart.None, (acc, s) => acc | s.Slot),
                People: g.First().People,
                SlotCount: g.Count(),
                FirstSlot: g.Min(s => (int)s.Slot)))
            .OrderByDescending(g => g.SlotCount)
            .ThenBy(g => g.FirstSlot)
            .First();

        return (groups.Parts, groups.People);
    }

    private static DayPart PartsOn(Participant participant, DateOnly date)
        => participant.Availabilities.TryGetValue(date, out var parts) ? parts : DayPart.None;
}
