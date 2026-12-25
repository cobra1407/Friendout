using FluentAssertions;
using Friendout.Domain.Context;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Services;

namespace Friendout.Test;

public class McpAccessTokenServiceTests
{
    private const string UserId = "mcp-user";

    [Test]
    public async Task CreateAsync_StoresOnlyTheHash_AndTheTokenValidates()
    {
        await using var context = await CreateContextAsync(nameof(CreateAsync_StoresOnlyTheHash_AndTheTokenValidates));
        var service = new McpAccessTokenService(context);

        var created = await service.CreateAsync(UserId, "Laptop", McpTokenScopes.ReadActivities);

        created.IsSuccess.Should().BeTrue();
        created.Data.RawToken.Should().StartWith("mcp_");
        context.McpAccessTokens.Single().TokenHash.Should().NotBe(created.Data.RawToken);

        var identity = await service.ValidateAsync(created.Data.RawToken);
        identity.Should().NotBeNull();
        identity!.UserId.Should().Be(UserId);
        identity.Scopes.Should().Be(McpTokenScopes.ReadActivities);
        context.McpAccessTokens.Single().LastUsedAt.Should().NotBeNull();
    }

    [TestCase(0)]
    [TestCase(366)]
    public async Task CreateAsync_WhenLifetimeOutOfRange_ReturnsFailure(int days)
    {
        await using var context = await CreateContextAsync($"{nameof(CreateAsync_WhenLifetimeOutOfRange_ReturnsFailure)}-{days}");
        var service = new McpAccessTokenService(context);

        var result = await service.CreateAsync(UserId, "Laptop", McpTokenScopes.ReadActivities, days);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("invalid_lifetime");
    }

    [TestCase(McpTokenScopes.None)]
    [TestCase((McpTokenScopes)512)] // First bit that is not a scope yet: must stay refused.
    public async Task CreateAsync_WhenScopesInvalid_ReturnsFailure(McpTokenScopes scopes)
    {
        await using var context = await CreateContextAsync($"{nameof(CreateAsync_WhenScopesInvalid_ReturnsFailure)}-{(int)scopes}");
        var service = new McpAccessTokenService(context);

        var result = await service.CreateAsync(UserId, "Laptop", scopes);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("invalid_scopes");
    }

    [Test]
    public async Task CreateAsync_WhenLimitReached_FailsUntilOneIsRevoked()
    {
        await using var context = await CreateContextAsync(nameof(CreateAsync_WhenLimitReached_FailsUntilOneIsRevoked));
        var service = new McpAccessTokenService(context);

        for (var i = 0; i < McpAccessTokenService.MaxActiveTokensPerUser; i++)
            (await service.CreateAsync(UserId, $"Client {i}", McpTokenScopes.All)).IsSuccess.Should().BeTrue();

        var refused = await service.CreateAsync(UserId, "One too many", McpTokenScopes.All);
        refused.ErrorMessage.Should().Be("token_limit_reached");

        await service.RevokeAsync(UserId, context.McpAccessTokens.First().Id);

        (await service.CreateAsync(UserId, "Replacement", McpTokenScopes.All)).IsSuccess.Should().BeTrue();
    }

    [Test]
    public async Task ValidateAsync_WhenRevoked_ReturnsNull()
    {
        await using var context = await CreateContextAsync(nameof(ValidateAsync_WhenRevoked_ReturnsNull));
        var service = new McpAccessTokenService(context);
        var created = await service.CreateAsync(UserId, "Laptop", McpTokenScopes.All);

        await service.RevokeAsync(UserId, created.Data.Token.Id);

        (await service.ValidateAsync(created.Data.RawToken)).Should().BeNull();
    }

    [Test]
    public async Task ValidateAsync_WhenExpired_ReturnsNull()
    {
        await using var context = await CreateContextAsync(nameof(ValidateAsync_WhenExpired_ReturnsNull));
        var service = new McpAccessTokenService(context);
        var created = await service.CreateAsync(UserId, "Laptop", McpTokenScopes.All);

        context.McpAccessTokens.Single().ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await context.SaveChangesAsync();

        (await service.ValidateAsync(created.Data.RawToken)).Should().BeNull();
    }

    [Test]
    public async Task ValidateAsync_WhenAccountPendingDeletion_ReturnsNull()
    {
        await using var context = await CreateContextAsync(nameof(ValidateAsync_WhenAccountPendingDeletion_ReturnsNull));
        var service = new McpAccessTokenService(context);
        var created = await service.CreateAsync(UserId, "Laptop", McpTokenScopes.All);

        context.Users.Single().DeletionScheduledAt = DateTime.UtcNow.AddDays(7);
        await context.SaveChangesAsync();

        (await service.ValidateAsync(created.Data.RawToken)).Should().BeNull();
    }

    [Test]
    public async Task RevokeAsync_WhenTokenBelongsToSomeoneElse_ReturnsFailure()
    {
        await using var context = await CreateContextAsync(nameof(RevokeAsync_WhenTokenBelongsToSomeoneElse_ReturnsFailure));
        var service = new McpAccessTokenService(context);
        var created = await service.CreateAsync(UserId, "Laptop", McpTokenScopes.All);

        var result = await service.RevokeAsync("another-user", created.Data.Token.Id);

        result.IsSuccess.Should().BeFalse();
        (await service.ValidateAsync(created.Data.RawToken)).Should().NotBeNull();
    }

    private static async Task<FriendoutDbContext> CreateContextAsync(string databaseName)
    {
        var context = TestDbContextFactory.CreateInMemoryContext(databaseName);
        context.Users.Add(new User { Id = UserId, Name = "Mcp User", Email = "mcp@example.com" });
        await context.SaveChangesAsync();
        return context;
    }
}
