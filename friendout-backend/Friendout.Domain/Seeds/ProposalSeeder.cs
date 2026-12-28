using Bogus;
using Friendout.Domain.Constants;
using Friendout.Domain.Context;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;

namespace Friendout.Domain.Seeds;

/// <summary>
/// Fills the database with fake proposals covering each state of their lifecycle, for development.
/// </summary>
public static class ProposalSeeder
{
    private enum Answers { OrganizerOnly, Partial, Everyone }

    private sealed record Scenario(
        string Title,
        string Description,
        int WindowStartInDays,
        int WindowLengthInDays,
        Answers Answers,
        ProposalStatus Status = ProposalStatus.Open,
        int CreatedDaysAgo = 3,
        int? DeadlinePassedDaysAgo = null,
        bool HasPlace = true,
        bool IsOnline = false,
        bool HasExcludedDays = false,
        string? LinkUrl = null);

    private static readonly Scenario[] Scenarios =
    [
        new("Who's up for bowling?", "Looking for an evening that suits as many people as possible.",
            5, 14, Answers.Partial),
        new("Weekend at the seaside", "Two days in Ostend, we will look for a place to share.",
            20, 30, Answers.Everyone),
        new("Autumn walk in the Ardennes", "About fifteen kilometres at an easy pace.",
            6, 10, Answers.Partial, CreatedDaysAgo: 16, DeadlinePassedDaysAgo: 2,
            LinkUrl: "https://www.komoot.com/tour/123456789"),
        new("Climbing for beginners", "I just had the idea, tell me if you are interested.",
            10, 21, Answers.OrganizerOnly, CreatedDaysAgo: 0, HasPlace: false),
        new("Online game night", "Any evening except the ones I removed.",
            2, 9, Answers.Partial, IsOnline: true, HasExcludedDays: true),
        new("Dinner out this weekend", "Very short window, answer quickly!",
            2, 2, Answers.Partial, CreatedDaysAgo: 1),
        new("Paintball", "Cancelled, the field is closed for works.",
            8, 14, Answers.Partial, ProposalStatus.Canceled),
        new("Indoor karting", "Nobody confirmed a date in time.",
            3, 14, Answers.Partial, ProposalStatus.Expired, CreatedDaysAgo: 25, DeadlinePassedDaysAgo: 10)
    ];

    /// <summary>
    /// Creates fake proposals, only if there is no proposal yet and fake users exist. Run it after
    /// <see cref="ActivitySeeder"/> to also get a proposal converted into an activity.
    /// </summary>
    /// <param name="db">The database context.</param>
    public static async Task SeedAsync(FriendoutDbContext db)
    {
        if (db.Proposals.Any())
            return;

        var users = SeedData.FakeUsers(db);
        if (users.Count == 0)
            return;

        var faker = new Faker();
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        foreach (var scenario in Scenarios)
        {
            var createdAt = now.AddDays(-scenario.CreatedDaysAgo);
            var windowStart = today.AddDays(scenario.WindowStartInDays);
            var windowEnd = windowStart.AddDays(scenario.WindowLengthInDays - 1);
            var organizer = faker.Random.ListItem(users);

            var proposal = new Proposal
            {
                Id = Guid.NewGuid().ToString(),
                Title = scenario.Title,
                Description = scenario.Description,
                WindowStart = windowStart,
                WindowEnd = windowEnd,
                ResponseDeadline = scenario.DeadlinePassedDaysAgo is { } daysAgo
                    ? now.AddDays(-daysAgo)
                    : ProposalPolicy.DefaultResponseDeadline(createdAt, windowStart, windowEnd),
                Status = scenario.Status,
                LinkUrl = scenario.LinkUrl,
                CreatedBy = organizer.Id,
                Localisation = !scenario.HasPlace ? null
                    : scenario.IsOnline ? SeedData.VirtualPlace(faker)
                    : SeedData.PhysicalPlace(faker),
                CreatedAt = createdAt,
                UpdatedAt = scenario.Status == ProposalStatus.Open ? createdAt : now.AddDays(-1)
            };

            if (scenario.HasExcludedDays)
            {
                foreach (var offset in new[] { 1, 4 })
                    proposal.ExcludedDays.Add(new ProposalExcludedDay { Date = windowStart.AddDays(offset) });
            }

            AddAnswers(faker, proposal, organizer, users, scenario.Answers, createdAt);
            db.Proposals.Add(proposal);
        }

        AddConvertedProposal(faker, db, users, now);

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Adds the answer of the organizer, then those of the other users.
    /// </summary>
    private static void AddAnswers(
        Faker faker, Proposal proposal, User organizer, List<User> users, Answers answers, DateTime createdAt)
    {
        var days = Enumerable
            .Range(0, proposal.WindowEnd.DayNumber - proposal.WindowStart.DayNumber + 1)
            .Select(proposal.WindowStart.AddDays)
            .Where(day => proposal.ExcludedDays.All(e => e.Date != day))
            .ToList();

        // A day that suits the organizer and everyone who answered, so there is a best date.
        var bestDay = faker.Random.ListItem(days);

        proposal.Interests.Add(BuildInterest(
            faker, organizer, createdAt, true, answers != Answers.OrganizerOnly, days, bestDay));

        if (answers == Answers.OrganizerOnly)
            return;

        var others = users.Where(u => u.Id != organizer.Id).ToList();

        foreach (var user in faker.Random.ListItems(others, faker.Random.Int(4, Math.Min(8, others.Count))))
        {
            var isInterested = faker.Random.Bool(0.8f);
            var hasSubmitted = isInterested && (answers == Answers.Everyone || faker.Random.Bool(0.6f));

            proposal.Interests.Add(BuildInterest(
                faker, user, createdAt, isInterested, hasSubmitted, days, bestDay));
        }
    }

    private static ProposalInterest BuildInterest(
        Faker faker, User user, DateTime createdAt, bool isInterested, bool hasSubmitted,
        List<DateOnly> days, DateOnly bestDay)
    {
        var interest = new ProposalInterest
        {
            UserId = user.Id,
            IsInterested = isInterested,
            AvailabilitySubmittedAt = hasSubmitted ? createdAt : null,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };

        if (!hasSubmitted)
            return interest;

        foreach (var day in days.Where(d => d == bestDay || faker.Random.Bool(0.35f)))
        {
            interest.Availabilities.Add(new ProposalAvailability
            {
                Date = day,
                DayParts = faker.Random.WeightedRandom(
                    [DayPart.WholeDay, DayPart.Evening, DayPart.Afternoon | DayPart.Evening],
                    [0.6f, 0.25f, 0.15f])
            });
        }

        return interest;
    }

    /// <summary>
    /// Adds a proposal which became one of the upcoming activities, if there is any.
    /// </summary>
    private static void AddConvertedProposal(Faker faker, FriendoutDbContext db, List<User> users, DateTime now)
    {
        var fakeUserIds = users.Select(u => u.Id).ToList();

        var activity = db.Activities
            .Where(a => a.StartAt > now && a.CreatedBy != null && fakeUserIds.Contains(a.CreatedBy))
            .OrderBy(a => a.StartAt)
            .FirstOrDefault();

        if (activity is null)
            return;

        var organizer = users.First(u => u.Id == activity.CreatedBy);
        var day = DateOnly.FromDateTime(activity.StartAt);
        var createdAt = now.AddDays(-10);

        var proposal = new Proposal
        {
            Title = activity.Title,
            Description = activity.Description,
            WindowStart = day.AddDays(-3),
            WindowEnd = day.AddDays(3),
            ResponseDeadline = now.AddDays(-1),
            Status = ProposalStatus.Converted,
            CreatedBy = organizer.Id,
            ConvertedActivityId = activity.Id,
            CreatedAt = createdAt,
            UpdatedAt = now
        };

        AddAnswers(faker, proposal, organizer, users, Answers.Everyone, createdAt);
        db.Proposals.Add(proposal);
    }
}
