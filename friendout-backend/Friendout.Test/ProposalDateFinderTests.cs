using Friendout.Domain.Enums;
using Friendout.Infrastructure.Utils;
using FluentAssertions;
using NUnit.Framework;

namespace Friendout.Test;

public class ProposalDateFinderTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);
    private static readonly DateOnly Start = new(2027, 1, 4);
    private static readonly DateOnly End = new(2027, 1, 17);

    private static DateOnly Day(int offset) => Start.AddDays(offset);

    private static ProposalDateFinder.Participant Person(
        string name,
        bool organizer = false,
        bool submitted = true,
        params (DateOnly Date, DayPart Parts)[] days)
        => new(name, name, organizer, submitted, days.ToDictionary(d => d.Date, d => d.Parts));

    private static (DateOnly, DayPart) Free(int offset, DayPart parts = DayPart.WholeDay) => (Day(offset), parts);

    private static List<Friendout.Domain.DTOs.Proposal.ProposalDateSuggestionDto> Find(params ProposalDateFinder.Participant[] people)
        => ProposalDateFinder.FindBestDates(Start, End, people, Today);

    [Test]
    public void ReturnsNothingWhenTheOrganizerHasNotAnswered()
    {
        var result = Find(
            Person("Thomas", organizer: true, submitted: false),
            Person("Lea", days: [Free(1)]));

        result.Should().BeEmpty();
    }

    [Test]
    public void ReturnsNothingWhenTheOrganizerIsAlone()
    {
        var result = Find(Person("Thomas", organizer: true, days: [Free(1), Free(2)]));

        result.Should().BeEmpty();
    }

    [Test]
    public void RanksByNumberOfAvailablePeople()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1), Free(2), Free(3)]),
            Person("Lea", days: [Free(2), Free(3)]),
            Person("Paul", days: [Free(3)]));

        // Day 1 is left out: only the organizer could come.
        result.Select(r => r.Date).Should().Equal(Day(3), Day(2));
        result[0].AvailableCount.Should().Be(3);
        result[1].AvailableCount.Should().Be(2);
    }

    [Test]
    public void OnEqualCount_PrefersTheDateWhereMorePeopleAreFreeAllDay()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1), Free(5)]),
            Person("Lea", days: [Free(1, DayPart.Evening), Free(5)]));

        // Same number of people, but day 5 does not restrict anyone to a time slot.
        result.Select(r => r.Date).Should().Equal(Day(5), Day(1));
    }

    [Test]
    public void OnFullTie_PrefersTheEarliestDate()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(6), Free(2), Free(4)]),
            Person("Lea", days: [Free(6), Free(2), Free(4)]));

        result.Select(r => r.Date).Should().Equal(Day(2), Day(4), Day(6));
    }

    [Test]
    public void SuggestsAtMostThreeDates()
    {
        var days = Enumerable.Range(0, 6).Select(i => Free(i)).ToArray();

        var result = Find(
            Person("Thomas", organizer: true, days: days),
            Person("Lea", days: days));

        result.Should().HaveCount(ProposalDateFinder.MaxSuggestions);
    }

    [Test]
    public void TwoPeopleFreeOnDifferentPartsOfTheSameDayDoNotMeet()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1, DayPart.Morning)]),
            Person("Lea", days: [Free(1, DayPart.Evening)]));

        result.Should().BeEmpty();
    }

    [Test]
    public void SuggestsTheSlotThatSuitsTheMostPeople()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1)]),
            Person("Lea", days: [Free(1, DayPart.Evening)]),
            Person("Paul", days: [Free(1, DayPart.Evening)]));

        var suggestion = result.Should().ContainSingle().Subject;
        suggestion.DayParts.Should().Be(DayPart.Evening);
        suggestion.AvailableCount.Should().Be(3);
    }

    [Test]
    public void EveryoneFreeAllDayGivesAWholeDay()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1)]),
            Person("Lea", days: [Free(1)]));

        result.Single().DayParts.Should().Be(DayPart.WholeDay);
    }

    [Test]
    public void SlotsGatheringTheSamePeopleAreMerged()
    {
        var both = DayPart.Morning | DayPart.Evening;

        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1, both)]),
            Person("Lea", days: [Free(1, both)]));

        result.Single().DayParts.Should().Be(both);
    }

    [Test]
    public void TheOrganizerMustBeAvailable()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1)]),
            Person("Lea", days: [Free(2)]),
            Person("Paul", days: [Free(2)]));

        // Day 2 suits two friends but not the organizer, and day 1 suits only the organizer.
        result.Should().BeEmpty();
    }

    [Test]
    public void ListsWhoIsAvailableWhoIsNotAndWhoHasNotAnswered()
    {
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1)]),
            Person("Lea", days: [Free(1)]),
            Person("Paul"),
            Person("Anna", submitted: false));

        var suggestion = result.Should().ContainSingle().Subject;
        suggestion.AvailableUsernames.Should().BeEquivalentTo("Thomas", "Lea");
        suggestion.UnavailableUsernames.Should().Equal("Paul");
        suggestion.PendingUsernames.Should().Equal("Anna");
        suggestion.InterestedCount.Should().Be(4);
    }

    [Test]
    public void PeopleWhoHaveNotAnsweredAreNeverCountedAsAvailable()
    {
        // Their (empty) availabilities must not matter, only the submission flag.
        var result = Find(
            Person("Thomas", organizer: true, days: [Free(1)]),
            Person("Anna", submitted: false, days: [Free(1)]));

        result.Should().BeEmpty();
    }

    [Test]
    public void DaysBeforeTodayAreNeverSuggested()
    {
        var days = new[] { Free(0), Free(1) };

        var result = ProposalDateFinder.FindBestDates(
            Start, End,
            [Person("Thomas", organizer: true, days: days), Person("Lea", days: days)],
            today: Day(1));

        result.Select(r => r.Date).Should().Equal(Day(1));
    }
}
