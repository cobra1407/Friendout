using Bogus;
using Friendout.Domain.Context;
using Friendout.Domain.Models;

namespace Friendout.Domain.Seeds;

/// <summary>
/// Fills an empty database with fake users, for development.
/// </summary>
public static class UserSeeder
{
    private const int AmountOfUsers = 25;

    /// <summary>
    /// Creates fake users, only if the database has no user yet.
    /// </summary>
    /// <param name="db">The database context.</param>
    public static async Task SeedAsync(FriendoutDbContext db)
    {
        if (db.Users.Any())
            return;

        var faker = new Faker();

        for (var i = 1; i <= AmountOfUsers; i++)
        {
            var createdAt = faker.Date.Recent(180, DateTime.UtcNow);

            db.Users.Add(new User
            {
                Id = Guid.NewGuid().ToString(),
                Name = faker.Name.FullName(),
                Email = $"user{i}{SeedData.EmailDomain}",
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            });
        }

        await db.SaveChangesAsync();
    }
}
