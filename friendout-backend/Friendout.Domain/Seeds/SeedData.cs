using Bogus;
using Friendout.Domain.Constants;
using Friendout.Domain.Context;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;

namespace Friendout.Domain.Seeds;

/// <summary>
/// Data and helpers shared by the development seeders.
/// </summary>
internal static class SeedData
{
    /// <inheritdoc cref="SeedAccounts.EmailDomain"/>
    public const string EmailDomain = SeedAccounts.EmailDomain;

    private static readonly (string Name, string Address, string Coordinates)[] Places =
    [
        ("Namur Citadel", "Route Merveilleuse 64, 5000 Namur", "50.4592,4.8628"),
        ("Eau d'Heure Lakes", "Route de la Plate Taille 99, 6440 Froidchapelle", "50.1893,4.3846"),
        ("Mons Main Square", "Grand-Place, 7000 Mons", "50.4546,3.9522"),
        ("Villers Abbey", "Rue de l'Abbaye 55, 1495 Villers-la-Ville", "50.5913,4.5290"),
        ("Freyr Rocks", "Freÿr, 5540 Hastière", "50.2262,4.8893"),
        ("Mariemont Park", "Chaussée de Mariemont 100, 7140 Morlanwelz", "50.4700,4.2625"),
        ("Charleroi city centre", "Place Verte, 6000 Charleroi", "50.4108,4.4446"),
        ("Gileppe Dam", "Route de la Gileppe 55A, 4845 Jalhay", "50.5872,5.9700"),
        ("Vecquée Woods", "5100 Namur", "50.4330,4.8100"),
        ("Guillemins Station", "Place des Guillemins 2, 4000 Liège", "50.6242,5.5667")
    ];

    private static readonly string[] Channels = ["#general", "Chill voice lounge", "#game-night"];

    /// <summary>Returns the fake users of the database, oldest first.</summary>
    public static List<User> FakeUsers(FriendoutDbContext db) =>
        db.Users.Where(u => u.Email != null && u.Email.EndsWith(EmailDomain))
            .OrderBy(u => u.CreatedAt)
            .ToList();

    /// <summary>Builds a physical place, either as a postal address or as a map link.</summary>
    public static Localisation PhysicalPlace(Faker faker)
    {
        var place = faker.Random.ArrayElement(Places);
        var isMapLink = faker.Random.Bool(0.35f);

        return new Localisation
        {
            Type = isMapLink ? LocalisationType.MapLink : LocalisationType.Address,
            Address = isMapLink ? null : place.Address,
            MapLink = isMapLink ? $"https://www.google.com/maps?q={place.Coordinates}" : null,
            DisplayName = place.Name
        };
    }

    /// <summary>Builds an online place, with or without a channel name.</summary>
    public static Localisation VirtualPlace(Faker faker)
    {
        var channel = faker.Random.Bool(0.7f) ? faker.Random.ArrayElement(Channels) : null;

        return new Localisation
        {
            Type = LocalisationType.Virtual,
            VirtualUrl = "https://discord.gg/friendout-demo",
            ChannelName = channel,
            DisplayName = channel ?? "Online"
        };
    }
}
