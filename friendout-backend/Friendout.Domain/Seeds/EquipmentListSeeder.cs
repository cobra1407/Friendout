using Bogus;
using Friendout.Domain.Context;
using Friendout.Domain.Models;

namespace Friendout.Domain.Seeds;

/// <summary>
/// Gives the fake users some reusable equipment lists, for development.
/// </summary>
public static class EquipmentListSeeder
{
    private static readonly (string Name, string Icon, string[] Items)[] Lists =
    [
        ("Hiking", "footprints", ["Hiking boots", "Backpack", "Water bottle", "Windbreaker"]),
        ("Camping", "tent", ["Tent", "Sleeping bag", "Headlamp", "Camping stove", "Cooler"]),
        ("Bike ride", "bike", ["Bike", "Helmet", "Repair kit", "Bike lock"]),
        ("Ski", "snowflake", ["Skis", "Ski boots", "Gloves", "Ski goggles"]),
        ("Barbecue", "utensils", ["Barbecue", "Charcoal", "Reusable tableware"]),
        ("Game night", "gamepad-2", ["Board games", "Playing cards", "Dice", "Controllers"])
    ];

    /// <summary>
    /// Creates lists for some fake users, only if there is no equipment list yet.
    /// </summary>
    /// <param name="db">The database context.</param>
    public static async Task SeedAsync(FriendoutDbContext db)
    {
        if (db.EquipmentLists.Any())
            return;

        var faker = new Faker();

        foreach (var user in SeedData.FakeUsers(db).Take(10))
        {
            foreach (var (name, icon, items) in faker.Random.ArrayElements(Lists, faker.Random.Int(1, 3)))
            {
                db.EquipmentLists.Add(new EquipmentList
                {
                    UserId = user.Id,
                    Name = name,
                    Icon = icon,
                    Items = items.Select(item => new EquipmentListItem { Name = item }).ToList()
                });
            }
        }

        await db.SaveChangesAsync();
    }
}
