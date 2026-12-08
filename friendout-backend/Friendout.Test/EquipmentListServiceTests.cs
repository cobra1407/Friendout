using FluentAssertions;
using Friendout.Domain.Constants;
using Friendout.Domain.DTOs.EquipmentList;
using Friendout.Infrastructure.Services;

namespace Friendout.Test;

public class EquipmentListServiceTests
{
    private const string UserId = "user-1";

    [Test]
    public async Task CreateEquipmentListAsync_WithValidContent_Succeeds()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(CreateEquipmentListAsync_WithValidContent_Succeeds));
        var service = CreateService(context);

        var result = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto
        {
            Name = " Hiking ",
            Icon = "mountain",
            Items = ["Boots", "boots", " Water "]
        });

        result.IsSuccess.Should().BeTrue();
        result.Data!.Name.Should().Be("Hiking");
        result.Data.Icon.Should().Be("mountain");
        result.Data.Items.Should().Equal("Boots", "Water");
    }

    [Test]
    public async Task CreateEquipmentListAsync_WhenNameIsTooLong_ReturnsFailure()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(CreateEquipmentListAsync_WhenNameIsTooLong_ReturnsFailure));
        var service = CreateService(context);

        var result = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto
        {
            Name = new string('a', ValidationLimits.MaxNameLength + 1)
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Name is too long");
        context.EquipmentLists.Should().BeEmpty();
    }

    [Test]
    public async Task CreateEquipmentListAsync_WhenAnItemIsTooLong_ReturnsFailure()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(CreateEquipmentListAsync_WhenAnItemIsTooLong_ReturnsFailure));
        var service = CreateService(context);

        var result = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto
        {
            Name = "Hiking",
            Items = [new string('a', ValidationLimits.MaxNameLength + 1)]
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("An item name is too long");
    }

    [Test]
    public async Task CreateEquipmentListAsync_WhenThereAreTooManyItems_ReturnsFailure()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(CreateEquipmentListAsync_WhenThereAreTooManyItems_ReturnsFailure));
        var service = CreateService(context);

        var result = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto
        {
            Name = "Everything",
            Items = Enumerable.Range(1, ValidationLimits.MaxEquipmentListItems + 1).Select(i => $"Item {i}").ToList()
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Too many items in the list");
    }

    [Test]
    public async Task CreateEquipmentListAsync_WhenDuplicatesBringTheCountOverTheLimit_StillSucceeds()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(CreateEquipmentListAsync_WhenDuplicatesBringTheCountOverTheLimit_StillSucceeds));
        var service = CreateService(context);

        // Duplicates are dropped before counting, so they must not count against the limit.
        var result = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto
        {
            Name = "Repeated",
            Items = Enumerable.Repeat("Boots", ValidationLimits.MaxEquipmentListItems + 20).ToList()
        });

        result.IsSuccess.Should().BeTrue();
        result.Data!.Items.Should().ContainSingle();
    }

    [Test]
    public async Task CreateEquipmentListAsync_WhenTheUserHasTooManyLists_ReturnsFailure()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(CreateEquipmentListAsync_WhenTheUserHasTooManyLists_ReturnsFailure));
        var service = CreateService(context);

        for (var i = 0; i < ValidationLimits.MaxEquipmentListsPerUser; i++)
            (await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto { Name = $"List {i}" }))
                .IsSuccess.Should().BeTrue();

        var refused = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto { Name = "One too many" });
        var otherUser = await service.CreateEquipmentListAsync("user-2", new CreateEquipmentListDto { Name = "One too many" });

        refused.IsSuccess.Should().BeFalse();
        refused.ErrorMessage.Should().Be("You have reached the maximum number of equipment lists");
        otherUser.IsSuccess.Should().BeTrue();
    }

    [Test]
    public async Task UpdateEquipmentListAsync_WhenThereAreTooManyItems_ReturnsFailureAndKeepsTheList()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(UpdateEquipmentListAsync_WhenThereAreTooManyItems_ReturnsFailureAndKeepsTheList));
        var service = CreateService(context);
        var created = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto
        {
            Name = "Hiking",
            Items = ["Boots"]
        });

        var result = await service.UpdateEquipmentListAsync(created.Data!.Id, UserId, new UpdateEquipmentListDto
        {
            Name = "Hiking",
            Items = Enumerable.Range(1, ValidationLimits.MaxEquipmentListItems + 1).Select(i => $"Item {i}").ToList()
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Too many items in the list");
        (await service.GetEquipmentListByIdAsync(created.Data.Id, UserId)).Data!.Items.Should().Equal("Boots");
    }

    [Test]
    public async Task UpdateEquipmentListAsync_WhenTheListBelongsToSomeoneElse_ReturnsNotFound()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext(nameof(UpdateEquipmentListAsync_WhenTheListBelongsToSomeoneElse_ReturnsNotFound));
        var service = CreateService(context);
        var created = await service.CreateEquipmentListAsync(UserId, new CreateEquipmentListDto { Name = "Hiking" });

        var result = await service.UpdateEquipmentListAsync(created.Data!.Id, "user-2", new UpdateEquipmentListDto { Name = "Stolen" });

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Equipment list not found");
    }

    private static EquipmentListService CreateService(Friendout.Domain.Context.FriendoutDbContext context)
        => new(context, TestLogger<EquipmentListService>.Instance);
}
