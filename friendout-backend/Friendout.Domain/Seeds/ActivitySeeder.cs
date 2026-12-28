using Friendout.Domain.Context;
using Friendout.Domain.Models;
using Bogus;
using Friendout.Domain.Enums;

namespace Friendout.Domain.Seeds;

/// <summary>
/// Fills the database with fake activities (with sub-activities, equipment and participants), for development.
/// </summary>
public static class ActivitySeeder
{
    /// <summary>
    /// One entry per activity "genre": sample titles/descriptions to pick from,
    /// a pool of relevant sub-activity names (steps/moments of the day) and a
    /// pool of relevant equipment names.
    /// </summary>
    private sealed record ActivityTemplate(
        string[] Titles,
        string[] Descriptions,
        string[] SubActivityNames,
        string[] Equipments,
        bool IsOnline = false);

    private const int AmountOfActivities = 36;

    private static readonly string[] Comments =
    [
        "Count me in!",
        "Can someone give me a lift from Namur?",
        "I'll bring the drinks.",
        "Is there any parking nearby?",
        "I'll be 20 minutes late, start without me.",
        "Is it still on if it rains?",
        "That was great, when do we do it again?",
        "Are beginners welcome?",
        "Here is the route I had in mind: https://www.komoot.com/tour/123456789",
        "Quick reminder: bring something warm, it gets chilly in the evening. I also have a free seat in my car if anyone needs it."
    ];

    private static readonly ActivityTemplate[] Templates =
    [
        new ActivityTemplate(
            Titles: ["Hike in the High Fens", "Walk in the Sonian Forest", "Trek through the Semois valley", "Night hike under the stars"],
            Descriptions:
            [
                "A few hours of hiking through beautiful landscapes, bring good shoes and water.",
                "A relaxed walk in nature, suitable for all levels, perfect for catching up.",
                "A sporty outing with a decent climb, picnic planned at the top."
            ],
            SubActivityNames: ["Climb", "Picnic break", "Viewpoint", "Descent"],
            Equipments: ["Hiking boots", "Backpack", "Water bottle", "Walking poles", "Windbreaker", "Headlamp"]),

        new ActivityTemplate(
            Titles: ["Camping weekend by the lake", "Mountain bivouac", "Wild camping in the woods"],
            Descriptions:
            [
                "Two days of camping with a campfire, games and a swim if the weather allows.",
                "A night under the stars far from everything, the perfect way to disconnect.",
                "A relaxing weekend outdoors with something for everyone."
            ],
            SubActivityNames: ["Pitching camp", "Campfire", "Morning hike", "Cleaning up"],
            Equipments: ["Tent", "Sleeping bag", "Air mattress", "Headlamp", "Camping stove", "Cooler"]),

        new ActivityTemplate(
            Titles: ["Friendly football match", "Beach volleyball tournament", "Basketball in the park"],
            Descriptions:
            [
                "A friendly match, all levels welcome, relaxed atmosphere guaranteed.",
                "A small, friendly tournament, remember to wear sports clothes.",
                "A sports session followed by some time to recover together."
            ],
            SubActivityNames: ["Warm-up", "Match", "Cool-down"],
            Equipments: ["Ball", "Jerseys", "Bibs", "Whistle", "Net"]),

        new ActivityTemplate(
            Titles: ["Board game night", "Video game tournament", "Escape room with friends"],
            Descriptions:
            [
                "A cosy evening with several games, drinks and snacks provided.",
                "A friendly tournament with a few prizes, good mood guaranteed.",
                "Team puzzle solving, booked in advance."
            ],
            SubActivityNames: ["Welcome", "First rounds", "Snack break", "Final"],
            Equipments: ["Board games", "Playing cards", "Dice", "Controllers"]),

        new ActivityTemplate(
            Titles: ["Barbecue with friends", "Housewarming dinner", "Sunday brunch"],
            Descriptions:
            [
                "An outdoor meal, everyone brings a dish or a drink.",
                "Let's celebrate together over a good home-cooked meal.",
                "A quiet brunch to start Sunday the right way."
            ],
            SubActivityNames: ["Preparation", "Drinks", "Meal", "Nightcap"],
            Equipments: ["Barbecue", "Charcoal", "Cooler", "Cooking utensils", "Reusable tableware"]),

        new ActivityTemplate(
            Titles: ["Kayaking down the river", "Paddleboarding on the lake", "Sailing afternoon"],
            Descriptions:
            [
                "A calm river descent, guidance available for beginners.",
                "Beginner or improver, whatever your level, gear provided on site.",
                "A day on the water with a picnic on a beach only reachable by boat."
            ],
            SubActivityNames: ["Safety briefing", "Launch", "On the water", "Back to the jetty"],
            Equipments: ["Wetsuit", "Kayak", "Life jacket", "Fins", "Dry bag"]),

        new ActivityTemplate(
            Titles: ["Indoor climbing session", "Crag climbing", "Bouldering with friends"],
            Descriptions:
            [
                "Climbing for all levels, introduction available on site.",
                "An outdoor outing led by an experienced climber from the group.",
                "A laid-back bouldering session, great for improving together."
            ],
            SubActivityNames: ["Warm-up", "Easy routes", "Hard routes", "Stretching"],
            Equipments: ["Harness", "Climbing rope", "Climbing shoes", "Helmet", "Chalk"]),

        new ActivityTemplate(
            Titles: ["Countryside bike ride", "Mountain biking in the forest", "City cycling tour"],
            Descriptions:
            [
                "An easy route for everyone, with a photo stop on the way.",
                "A sportier ride with a few technical sections.",
                "Discover new neighbourhoods by bike."
            ],
            SubActivityNames: ["Departure", "Refreshment stop", "Arrival"],
            Equipments: ["Bike", "Helmet", "Repair kit", "Bike lock", "Water bottle"]),

        new ActivityTemplate(
            Titles: ["Ski day with friends", "Snowboard weekend", "Snowshoeing for beginners"],
            Descriptions:
            [
                "A day on the slopes, all levels welcome, with a lunch break at the chalet.",
                "A relaxing weekend in the mountains between riding and raclette.",
                "A beginner-friendly snowshoe walk, guidance available."
            ],
            SubActivityNames: ["Morning on the slopes", "Lunch break", "Afternoon on the slopes", "Après-ski"],
            Equipments: ["Skis", "Ski boots", "Helmet", "Ski goggles", "Gloves"]),

        new ActivityTemplate(
            Titles: ["Movie night out", "Evening at the theatre", "Open-air concert"],
            Descriptions:
            [
                "The film, then a drink to talk it over.",
                "A cultural evening, seats need to be booked in advance.",
                "An outdoor concert, bring a blanket to sit on."
            ],
            SubActivityNames: ["Show", "Drinks and debrief"],
            Equipments: ["Tickets", "Picnic blanket"]),

        new ActivityTemplate(
            Titles: ["Friday bowling", "Karting afternoon", "Laser tag with the crew"],
            Descriptions:
            [
                "Booked for the group, confirm you are coming so we can adjust the number of places.",
                "A friendly competition, last place buys the round."
            ],
            SubActivityNames: ["First round", "Rematch", "Closing drink"],
            Equipments: ["Socks", "Trainers"]),

        new ActivityTemplate(
            Titles: ["Minecraft night", "Rocket League tournament", "Online role-playing session"],
            Descriptions:
            [
                "Meet on the voice channel, the server opens fifteen minutes early.",
                "An online evening, beginners welcome."
            ],
            SubActivityNames: ["Setup", "Main session", "Debrief"],
            Equipments: ["Headset", "Controllers"],
            IsOnline: true)
    ];

    /// <summary>
    /// Creates fake activities (past, ongoing and upcoming), only if there is no activity yet.
    /// Nothing is created without fake users, so real accounts never get invented answers.
    /// </summary>
    /// <param name="db">The database context.</param>
    public static async Task SeedAsync(FriendoutDbContext db)
    {
        if (db.Activities.Any())
            return;

        var users = SeedData.FakeUsers(db);
        if (users.Count == 0)
            return;

        var faker = new Faker();
        var equipmentCache = await GetOrCreateEquipmentAsync(db, Templates.SelectMany(t => t.Equipments));
        var now = DateTime.UtcNow;

        for (var i = 0; i < AmountOfActivities; i++)
        {
            // Cycling through the templates guarantees that every kind of activity shows up.
            var template = Templates[i % Templates.Length];

            // The first activities are past ones, then one ongoing, one tomorrow, the rest upcoming.
            var startAt = i switch
            {
                < 8 => now.Date.AddDays(-faker.Random.Int(2, 90)).AddHours(faker.Random.Int(8, 19)),
                8 => now.AddHours(-1),
                9 => now.AddDays(1),
                _ => now.Date.AddDays(faker.Random.Int(2, 120)).AddHours(faker.Random.Int(8, 19))
            };

            // Some activities have no end, some last several days.
            var endAt = startAt.AddHours(i % 13 == 7 ? 50 : faker.Random.Int(2, 6));
            var hasEnd = i % 9 != 5;

            var createdAt = (startAt < now ? startAt : now).AddDays(-faker.Random.Int(1, 30));
            var creator = faker.Random.ListItem(users);

            var activity = new Activity
            {
                Id = Guid.NewGuid().ToString(),
                Title = faker.Random.ArrayElement(template.Titles),
                Description = faker.Random.ArrayElement(template.Descriptions),
                StartAt = startAt,
                EndAt = hasEnd ? endAt : null,
                Localisation = template.IsOnline ? SeedData.VirtualPlace(faker) : SeedData.PhysicalPlace(faker),
                // No price, free, or paid.
                EstimatedPrice = (i % 4) switch
                {
                    0 => null,
                    1 => 0,
                    _ => Math.Round(faker.Random.Double(3, 120), 2)
                },
                CreatedBy = creator.Id,
                CreatedAt = createdAt,
                UpdatedAt = createdAt,
                // Marked as sent so the reminder service does not email the fake users.
                ReminderSentAt = now
            };

            // Edge cases for the layout: very long title, long unbroken URL in the description.
            if (i == 10)
                activity.Title = "A big day of activities with friends: hiking, barbecue, outdoor games and an evening around the fire to finish";
            if (i == 11)
                activity.Description += " https://www.example.com/a-deliberately-very-long-link-without-any-space-to-test-line-wrapping-in-cards-and-on-the-detail-page";

            var participants = AddParticipants(faker, activity, creator, users, createdAt);

            var participating = participants.Count(p => p.Status == ParticipationStatus.Participating);
            activity.MaxParticipants = (i % 5) switch
            {
                0 => participating,     // full
                1 => participating + 2, // almost full
                _ => null               // no limit
            };

            AddSubActivities(faker, activity, template, startAt, endAt, participants);
            AddEquipments(faker, activity, template, equipmentCache);
            AddBroughtEquipments(faker, activity, participants);
            AddComments(faker, activity, users, createdAt, now);

            db.Activities.Add(activity);
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Adds the creator and a random group of users, with a mix of answers.
    /// </summary>
    private static List<UserParticipation> AddParticipants(
        Faker faker, Activity activity, User creator, List<User> users, DateTime createdAt)
    {
        var others = users.Where(u => u.Id != creator.Id).ToList();
        var invited = faker.Random.ListItems(others, faker.Random.Int(0, Math.Min(12, others.Count)));

        var participants = invited
            .Select(u => new UserParticipation
            {
                ActivityId = activity.Id,
                UserId = u.Id,
                Status = faker.Random.WeightedRandom(
                    [ParticipationStatus.Participating, ParticipationStatus.Maybe, ParticipationStatus.NotParticipating],
                    [0.65f, 0.2f, 0.15f]),
                CreatedAt = createdAt
            })
            .Append(new UserParticipation
            {
                ActivityId = activity.Id,
                UserId = creator.Id,
                Status = ParticipationStatus.Participating,
                CreatedAt = createdAt
            })
            .ToList();

        foreach (var participation in participants)
            activity.UserParticipations.Add(participation);

        return participants;
    }

    /// <summary>
    /// Makes some participants bring part of the equipment of the activity.
    /// </summary>
    private static void AddBroughtEquipments(
        Faker faker, Activity activity, List<UserParticipation> participants)
    {
        var coming = participants.Where(p => p.Status == ParticipationStatus.Participating).ToList();
        if (coming.Count == 0)
            return;

        // Leaves some equipment unclaimed on purpose.
        foreach (var needed in activity.ActivityEquipments!.Where(_ => faker.Random.Bool(0.6f)))
        {
            activity.UserEquipments.Add(new UserEquipment
            {
                ActivityId = activity.Id,
                EquipmentId = needed.EquipmentId,
                UserId = faker.Random.ListItem(coming).UserId,
                Quantity = faker.Random.Int(1, needed.Quantity)
            });
        }
    }

    /// <summary>
    /// Adds 0 to 5 comments to the activity.
    /// </summary>
    private static void AddComments(
        Faker faker, Activity activity, List<User> users, DateTime createdAt, DateTime now)
    {
        var count = faker.Random.Int(0, 5);

        for (var i = 0; i < count; i++)
        {
            var postedAt = faker.Date.Between(createdAt, now);

            activity.Comments.Add(new ActivityComment
            {
                ActivityId = activity.Id,
                UserId = faker.Random.ListItem(users).Id,
                Content = faker.Random.ArrayElement(Comments),
                CreatedAt = postedAt,
                UpdatedAt = postedAt
            });
        }
    }

    /// <summary>
    /// Loads existing equipment by name and creates any missing ones (Equipment.Name is unique),
    /// so the same equipment row is reused/linked across multiple activities instead of duplicated.
    /// </summary>
    private static async Task<Dictionary<string, Equipment>> GetOrCreateEquipmentAsync(
        FriendoutDbContext db, IEnumerable<string> equipmentNames)
    {
        var distinctNames = equipmentNames.Distinct().ToList();
        var existing = db.Equipment
            .Where(e => distinctNames.Contains(e.Name))
            // Same case-insensitive comparison as the unique index of the database.
            .ToDictionary(e => e.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var name in distinctNames)
        {
            if (existing.ContainsKey(name))
                continue;

            var equipment = new Equipment { Id = Guid.NewGuid().ToString(), Name = name };
            db.Equipment.Add(equipment);
            existing[name] = equipment;
        }

        // Flush so newly created equipment gets persisted Ids we can safely
        // reference from ActivityEquipment rows added later in the same run.
        await db.SaveChangesAsync();

        return existing;
    }

    /// <summary>
    /// Adds 0 to 3 sub-activities to <paramref name="activity"/>, each with its own
    /// localisation, answers and a time slot contained within the parent activity's window.
    /// </summary>
    private static void AddSubActivities(
        Faker faker, Activity activity, ActivityTemplate template,
        DateTime startAt, DateTime endAt, List<UserParticipation> participants)
    {
        var subActivityCount = faker.Random.Int(0, Math.Min(3, template.SubActivityNames.Length));
        // Keeps the order of the template, so that "Descent" never comes before "Climb".
        var chosenNames = faker.Random.ArrayElements(template.SubActivityNames, subActivityCount)
            .OrderBy(name => Array.IndexOf(template.SubActivityNames, name))
            .ToList();

        var totalMinutes = Math.Max(1, (endAt - startAt).TotalMinutes);
        var sliceLength = totalMinutes / chosenNames.Count;

        for (int i = 0; i < chosenNames.Count; i++)
        {
            var subStart = startAt.AddMinutes(sliceLength * i);
            var subEnd = subStart.AddMinutes(sliceLength * faker.Random.Double(0.5, 1));

            var subLocalisation = template.IsOnline
                ? SeedData.VirtualPlace(faker)
                : SeedData.PhysicalPlace(faker);

            var subActivity = new SubActivity
            {
                Id = Guid.NewGuid().ToString(),
                Name = chosenNames[i],
                Localisation = subLocalisation,
                StartTime = subStart,
                EndTime = subEnd,
                Description = faker.Random.Bool(0.6f) ? $"{chosenNames[i]}: we meet on site." : null,
                Price = faker.Random.Bool(0.3f) ? Math.Round(faker.Random.Double(0, 50), 2) : null,
                ActivityId = activity.Id,
                CreatedAt = activity.CreatedAt,
                UpdatedAt = activity.UpdatedAt
            };

            activity.SubActivities.Add(subActivity);

            foreach (var participant in participants
                         .Where(p => p.Status != ParticipationStatus.NotParticipating && faker.Random.Bool(0.6f)))
            {
                activity.UserParticipations.Add(new UserParticipation
                {
                    ActivityId = activity.Id,
                    SubActivity = subActivity,
                    SubActivityId = subActivity.Id,
                    UserId = participant.UserId,
                    Status = participant.Status,
                    CreatedAt = participant.CreatedAt
                });
            }
        }
    }

    /// <summary>
    /// Links 2 to 5 equipment items relevant to the activity's category via ActivityEquipment.
    /// </summary>
    private static void AddEquipments(
        Faker faker, Activity activity, ActivityTemplate template,
        Dictionary<string, Equipment> equipmentCache)
    {
        int equipmentCount = faker.Random.Int(2, Math.Min(5, template.Equipments.Length));
        var chosenNames = faker.Random.ArrayElements(template.Equipments, equipmentCount);

        foreach (var name in chosenNames)
        {
            var equipment = equipmentCache[name];

            activity.ActivityEquipments!.Add(new ActivityEquipment
            {
                Id = Guid.NewGuid().ToString(),
                ActivityId = activity.Id,
                EquipmentId = equipment.Id,
                Equipment = equipment,
                Required = faker.Random.Bool(0.6f),
                Quantity = faker.Random.Int(1, 4),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
    }
}
