using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Friendout.Domain.Context;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Friendout.Test;

public class RefreshTokenServiceTests
{
    private static async Task<RefreshTokenService> CreateServiceAsync(FriendoutDbContext db)
    {
        db.Users.Add(new User { Id = "u1", Name = "User" });
        await db.SaveChangesAsync();
        return new RefreshTokenService(db, NullLogger<RefreshTokenService>.Instance);
    }

    [Test]
    public async Task Create_StoresOnlyTheHash()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(Create_StoresOnlyTheHash));
        var service = await CreateServiceAsync(db);

        var raw = await service.CreateAsync("u1");

        db.RefreshTokens.Single().Token.Should().NotBe(raw);
        (await service.ValidateAsync(raw)).Should().NotBeNull();
    }

    [Test]
    public async Task Validate_EndsAllSessions_WhenARotatedTokenIsReused()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(Validate_EndsAllSessions_WhenARotatedTokenIsReused));
        var service = await CreateServiceAsync(db);
        var first = await service.CreateAsync("u1");
        var second = await service.RotateAsync(first, "u1");

        (await service.ValidateAsync(first)).Should().BeNull();

        (await service.ValidateAsync(second)).Should().BeNull();
        db.RefreshTokens.Should().BeEmpty();
    }

    [Test]
    public async Task Validate_KeepsTheCurrentSession_WhenATokenFromBeforeANewLoginIsPresented()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(Validate_KeepsTheCurrentSession_WhenATokenFromBeforeANewLoginIsPresented));
        var service = await CreateServiceAsync(db);
        var oldDevice = await service.CreateAsync("u1");
        await service.RevokeAllAsync("u1");
        var current = await service.CreateAsync("u1");

        (await service.ValidateAsync(oldDevice)).Should().BeNull();

        (await service.ValidateAsync(current)).Should().NotBeNull();
    }
}
