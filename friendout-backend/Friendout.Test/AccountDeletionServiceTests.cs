using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Friendout.Domain.Context;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Options;
using Friendout.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Friendout.Test;

public class AccountDeletionServiceTests
{
    // -------------------------
    // Helpers
    // -------------------------

    private sealed class NullAppLogService : IAppLogService
    {
        public static readonly NullAppLogService Instance = new();
        public Task LogInfoAsync(string category, string message) => Task.CompletedTask;
        public Task LogWarningAsync(string category, string message) => Task.CompletedTask;
        public Task LogErrorAsync(string category, string message, Exception? ex = null) => Task.CompletedTask;
    }

    private sealed class NullNotificationDispatcher : INotificationDispatcher
    {
        public static readonly NullNotificationDispatcher Instance = new();
        public Task DispatchNotificationAsync(Guid userId, NotificationType type, System.Collections.Generic.Dictionary<string, string> data)
            => Task.CompletedTask;
    }

    internal sealed class FileServiceSpy : IFileService
    {
        public List<(string FileName, FileCategory Category)> Deleted { get; } = new();

        public Task<string> SaveFileAsync(FileUpload file, FileCategory category) => throw new NotSupportedException();
        public string GetFileUrl(string fileName, FileCategory category) => throw new NotSupportedException();
        public string GetFilePath(string fileName, FileCategory category) => throw new NotSupportedException();

        public Task DeleteFileAsync(string fileName, FileCategory category)
        {
            Deleted.Add((fileName, category));
            return Task.CompletedTask;
        }
    }

    private static IAccountDeletionService CreateService(FriendoutDbContext db, IFileService? files = null)
        => new AccountDeletionService(
            db,
            NullNotificationDispatcher.Instance,
            NullAppLogService.Instance,
            Options.Create(new AppOptions { Url = "https://localhost" }),
            new ConfigurationBuilder().Build(),
            files ?? new FileServiceSpy());

    /// <summary>Minimal valid Activity for tests — Localisation is required by the model.</summary>
    private static Activity CreateActivity(string createdBy) => new()
    {
        Title = "Test activity",
        Description = "Test description",
        StartAt = DateTime.UtcNow.AddDays(7),
        CreatedBy = createdBy,
        Localisation = new Localisation { Type = LocalisationType.Address, Address = "Somewhere" }
    };

    // -------------------------
    // DeleteUserDataAsync
    // -------------------------

    [Test]
    public async Task DeleteUserData_ReturnsFailure_WhenUserIsTheLastAdmin()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_ReturnsFailure_WhenUserIsTheLastAdmin));
        db.Users.Add(new User { Id = "admin", Name = "Admin", Role = UserRole.Admin });
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync("admin", false);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("last_admin");
        db.Users.Should().ContainSingle(u => u.Id == "admin");
    }

    [Test]
    public async Task DeleteUserData_RemovesUploadedFiles_AndAccessRequests()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_RemovesUploadedFiles_AndAccessRequests));
        db.Users.Add(new User
        {
            Id = "u1", Name = "User", Email = "user@example.com",
            AvatarUrl = "https://localhost/uploads/users/avatars/me.webp"
        });
        var activity = CreateActivity("u1");
        activity.Image = new Image
        {
            Url = "https://localhost/uploads/activities/images/hike.webp", Name = "hike", CreatedBy = "u1"
        };
        db.Activities.Add(activity);
        db.AccessRequests.Add(new AccessRequest { Email = "User@example.com" });
        db.AccessRequests.Add(new AccessRequest { Email = "other@example.com" });
        await db.SaveChangesAsync();
        var files = new FileServiceSpy();

        var result = await CreateService(db, files).DeleteUserDataAsync("u1", false);

        result.IsSuccess.Should().BeTrue();
        files.Deleted.Should().BeEquivalentTo(new[]
        {
            ("me.webp", FileCategory.UserAvatar),
            ("hike.webp", FileCategory.ActivityImage)
        });
        db.Images.Should().BeEmpty();
        db.AccessRequests.Should().ContainSingle(r => r.Email == "other@example.com");
    }

    [Test]
    public async Task DeleteUserData_KeepsImage_OfAnOrphanedActivity_AndIgnoresExternalAvatar()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_KeepsImage_OfAnOrphanedActivity_AndIgnoresExternalAvatar));
        db.Users.Add(new User { Id = "u1", Name = "User", AvatarUrl = "https://cdn.discordapp.com/avatars/1/a.png" });
        db.Users.Add(new User { Id = "u2", Name = "Other" });
        var activity = CreateActivity("u1");
        activity.Image = new Image
        {
            Url = "https://localhost/uploads/activities/images/hike.webp", Name = "hike", CreatedBy = "u1"
        };
        db.Activities.Add(activity);
        db.UserParticipation.Add(new UserParticipation { ActivityId = activity.Id, UserId = "u2" });
        await db.SaveChangesAsync();
        var files = new FileServiceSpy();

        await CreateService(db, files).DeleteUserDataAsync("u1", false);

        files.Deleted.Should().BeEmpty();
        db.Images.Should().ContainSingle();
    }

    [Test]
    public async Task DeleteUserData_ReturnsFailure_WhenUserNotFound()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_ReturnsFailure_WhenUserNotFound));

        var result = await CreateService(db).DeleteUserDataAsync("non-existent-id", deleteCreatedActivities: false);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("not_found");
    }

    [Test]
    public async Task DeleteUserData_RemovesTheUserRow_WhenNoCreatedActivities()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_RemovesTheUserRow_WhenNoCreatedActivities));
        var user = new User { Name = "Solo", Email = "solo@example.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync(user.Id, deleteCreatedActivities: false);

        result.IsSuccess.Should().BeTrue();
        db.Users.Should().BeEmpty();
    }

    [Test]
    public async Task DeleteUserData_RemovesPersonalData_ForTheDeletedUser()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_RemovesPersonalData_ForTheDeletedUser));
        var user = new User { Name = "Solo", Email = "solo@example.com" };
        db.Users.Add(user);
        db.RefreshTokens.Add(new RefreshToken { Token = "tok-1", UserId = user.Id, ExpiresAt = DateTime.UtcNow.AddDays(30) });
        db.Accounts.Add(new Account { UserId = user.Id, Provider = ProviderEnum.Discord, ProviderAccountId = "discord-123" });
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync(user.Id, deleteCreatedActivities: false);

        result.IsSuccess.Should().BeTrue();
        db.RefreshTokens.Should().BeEmpty();
        db.Accounts.Should().BeEmpty();
    }

    [Test]
    public async Task DeleteUserData_DeletesActivity_WhenUserWasTheOnlyOneInvolved()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_DeletesActivity_WhenUserWasTheOnlyOneInvolved));
        var user = new User { Name = "Solo Organizer" };
        db.Users.Add(user);
        var activity = CreateActivity(user.Id);
        db.Activities.Add(activity);
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync(user.Id, deleteCreatedActivities: false);

        result.IsSuccess.Should().BeTrue();
        db.Activities.Should().BeEmpty("nothing else referenced this activity, so it should be deleted outright");
    }

    [Test]
    public async Task DeleteUserData_OrphansActivity_WhenOtherParticipantsExist_AndChoiceIsFalse()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_OrphansActivity_WhenOtherParticipantsExist_AndChoiceIsFalse));
        var organizer   = new User { Name = "Organizer" };
        var participant = new User { Name = "Participant" };
        db.Users.AddRange(organizer, participant);
        var activity = CreateActivity(organizer.Id);
        db.Activities.Add(activity);
        db.UserParticipation.Add(new UserParticipation { ActivityId = activity.Id, UserId = participant.Id, Status = ParticipationStatus.Participating });
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync(organizer.Id, deleteCreatedActivities: false);

        result.IsSuccess.Should().BeTrue();
        db.Users.Should().ContainSingle().Which.Id.Should().Be(participant.Id);
        var remaining = db.Activities.Should().ContainSingle().Which;
        remaining.CreatedBy.Should().BeNull("the activity should be orphaned, not deleted, since another participant depends on it");
    }

    [Test]
    public async Task DeleteUserData_DeletesActivity_WhenOtherParticipantsExist_ButChoiceIsTrue()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_DeletesActivity_WhenOtherParticipantsExist_ButChoiceIsTrue));
        var organizer   = new User { Name = "Organizer" };
        var participant = new User { Name = "Participant" };
        db.Users.AddRange(organizer, participant);
        var activity = CreateActivity(organizer.Id);
        db.Activities.Add(activity);
        db.UserParticipation.Add(new UserParticipation { ActivityId = activity.Id, UserId = participant.Id, Status = ParticipationStatus.Participating });
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync(organizer.Id, deleteCreatedActivities: true);

        result.IsSuccess.Should().BeTrue();
        db.Activities.Should().BeEmpty("the user explicitly chose to delete their created activities, even shared ones");
    }

    [Test]
    public async Task DeleteUserData_RemovesTheUsersOwnParticipation_InSomeoneElsesActivity()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_RemovesTheUsersOwnParticipation_InSomeoneElsesActivity));
        var organizer = new User { Name = "Organizer" };
        var attendee  = new User { Name = "Attendee" };
        db.Users.AddRange(organizer, attendee);
        var activity = CreateActivity(organizer.Id);
        db.Activities.Add(activity);
        db.UserParticipation.Add(new UserParticipation { ActivityId = activity.Id, UserId = attendee.Id, Status = ParticipationStatus.Participating });
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync(attendee.Id, deleteCreatedActivities: false);

        result.IsSuccess.Should().BeTrue();
        db.UserParticipation.Should().BeEmpty();
        db.Activities.Should().ContainSingle("the organizer's activity is untouched by the attendee leaving");
    }

    [Test]
    public async Task DeleteUserData_RemovesComments_AuthoredByTheDeletedUser()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(DeleteUserData_RemovesComments_AuthoredByTheDeletedUser));
        var organizer = new User { Name = "Organizer" };
        var commenter = new User { Name = "Commenter" };
        db.Users.AddRange(organizer, commenter);
        var activity = CreateActivity(organizer.Id);
        db.Activities.Add(activity);
        db.Comments.Add(new ActivityComment { ActivityId = activity.Id, UserId = commenter.Id, Content = "Nice!" });
        await db.SaveChangesAsync();

        var result = await CreateService(db).DeleteUserDataAsync(commenter.Id, deleteCreatedActivities: false);

        result.IsSuccess.Should().BeTrue();
        db.Comments.Should().BeEmpty();
    }

    // -------------------------
    // RequestDeletionAsync
    // -------------------------

    [Test]
    public async Task RequestDeletion_ReturnsSuccess_WithoutCreatingARequest_WhenEmailNotFound()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(RequestDeletion_ReturnsSuccess_WithoutCreatingARequest_WhenEmailNotFound));

        var result = await CreateService(db).RequestDeletionAsync("nobody@example.com", deleteCreatedActivities: false);

        result.IsSuccess.Should().BeTrue();
        db.AccountDeletionRequests.Should().BeEmpty();
    }

    [Test]
    public async Task RequestDeletion_CreatesARequest_StoringTheUsersChoice()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(RequestDeletion_CreatesARequest_StoringTheUsersChoice));
        var user = new User { Name = "Thomas", Email = "thomas@example.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await CreateService(db).RequestDeletionAsync("thomas@example.com", deleteCreatedActivities: true);

        result.IsSuccess.Should().BeTrue();
        var request = db.AccountDeletionRequests.Should().ContainSingle().Which;
        request.UserId.Should().Be(user.Id);
        request.DeleteCreatedActivities.Should().BeTrue();
        request.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    // -------------------------
    // ConfirmDeletionAsync
    // -------------------------

    [Test]
    public async Task ConfirmDeletion_ReturnsFailure_WhenTokenDoesNotExist()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(ConfirmDeletion_ReturnsFailure_WhenTokenDoesNotExist));

        var result = await CreateService(db).ConfirmDeletionAsync("unknown-token");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("invalid_or_expired_token");
    }

    [Test]
    public async Task ConfirmDeletion_ReturnsFailure_WhenTokenIsExpired()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(ConfirmDeletion_ReturnsFailure_WhenTokenIsExpired));
        var user = new User { Name = "Thomas", Email = "thomas@example.com" };
        db.Users.Add(user);
        db.AccountDeletionRequests.Add(new AccountDeletionRequest
        {
            Token = "expired-token",
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddHours(-1)
        });
        await db.SaveChangesAsync();

        var result = await CreateService(db).ConfirmDeletionAsync("expired-token");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("invalid_or_expired_token");
        db.Users.Should().ContainSingle("an expired token must not delete the account");
    }

    [Test]
    public async Task ConfirmDeletion_SchedulesTheDeletion_UsingTheChoiceStoredAtRequestTime()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(ConfirmDeletion_SchedulesTheDeletion_UsingTheChoiceStoredAtRequestTime));
        var organizer   = new User { Name = "Organizer", Email = "organizer@example.com" };
        var participant = new User { Name = "Participant" };
        db.Users.AddRange(organizer, participant);
        var activity = CreateActivity(organizer.Id);
        db.Activities.Add(activity);
        db.UserParticipation.Add(new UserParticipation { ActivityId = activity.Id, UserId = participant.Id, Status = ParticipationStatus.Participating });
        db.AccountDeletionRequests.Add(new AccountDeletionRequest
        {
            Token = "valid-token",
            UserId = organizer.Id,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            DeleteCreatedActivities = true
        });
        await db.SaveChangesAsync();

        var result = await CreateService(db).ConfirmDeletionAsync("valid-token");

        result.IsSuccess.Should().BeTrue();
        organizer.DeletionScheduledAt.Should().BeAfter(DateTime.UtcNow);
        organizer.DeletionDeleteActivities.Should().BeTrue();
        db.Users.Should().HaveCount(2, "nothing is deleted before the grace period is over");
        db.Activities.Should().ContainSingle();
        db.AccountDeletionRequests.Should().BeEmpty("the confirmation link is single-use");
    }

    // -------------------------
    // Scheduled deletion
    // -------------------------

    [Test]
    public async Task ScheduleDeletion_KeepsTheAccount_RevokesRefreshTokens_AndStoresOnlyTheTokenHash()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(ScheduleDeletion_KeepsTheAccount_RevokesRefreshTokens_AndStoresOnlyTheTokenHash));
        var user = new User { Name = "Solo", Email = "solo@example.com" };
        db.Users.Add(user);
        db.RefreshTokens.Add(new RefreshToken { Token = "tok-1", UserId = user.Id, ExpiresAt = DateTime.UtcNow.AddDays(30) });
        await db.SaveChangesAsync();

        var result = await CreateService(db).ScheduleDeletionAsync(user.Id, true);

        result.IsSuccess.Should().BeTrue();
        result.Data!.ScheduledAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(7), TimeSpan.FromMinutes(1));
        result.Data.CancelToken.Should().NotBeNullOrEmpty();
        user.DeletionCancelTokenHash.Should().NotBeNull().And.NotBe(result.Data.CancelToken);
        user.DeletionDeleteActivities.Should().BeTrue();
        db.Users.Should().ContainSingle();
        db.RefreshTokens.Should().BeEmpty();
    }

    [Test]
    public async Task ScheduleDeletion_DoesNotChangeAPendingDeletion()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(ScheduleDeletion_DoesNotChangeAPendingDeletion));
        var user = new User { Name = "Solo" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var first = await service.ScheduleDeletionAsync(user.Id, false);

        var second = await service.ScheduleDeletionAsync(user.Id, true);

        second.Data!.ScheduledAt.Should().Be(first.Data!.ScheduledAt);
        second.Data.CancelToken.Should().BeNull();
        user.DeletionDeleteActivities.Should().BeFalse();
    }

    [Test]
    public async Task ScheduleDeletion_ReturnsFailure_WhenTheOtherAdminIsAlreadyPending()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(ScheduleDeletion_ReturnsFailure_WhenTheOtherAdminIsAlreadyPending));
        db.Users.Add(new User { Id = "a1", Name = "Alice", Role = UserRole.Admin });
        db.Users.Add(new User { Id = "a2", Name = "Bob", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        await service.ScheduleDeletionAsync("a1", false);

        var result = await service.ScheduleDeletionAsync("a2", false);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("last_admin");
    }

    [Test]
    public async Task CancelDeletionByToken_ClearsThePendingDeletion_Once()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(CancelDeletionByToken_ClearsThePendingDeletion_Once));
        var user = new User { Name = "Solo" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var scheduled = await service.ScheduleDeletionAsync(user.Id, true);

        var result = await service.CancelDeletionByTokenAsync(scheduled.Data!.CancelToken!);
        var again = await service.CancelDeletionByTokenAsync(scheduled.Data.CancelToken!);

        result.IsSuccess.Should().BeTrue();
        again.IsSuccess.Should().BeFalse();
        user.DeletionScheduledAt.Should().BeNull();
        user.DeletionCancelTokenHash.Should().BeNull();
        user.DeletionDeleteActivities.Should().BeFalse();
    }

    [Test]
    public async Task CancelDeletionByToken_ReturnsFailure_WhenTheDateHasPassed()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(CancelDeletionByToken_ReturnsFailure_WhenTheDateHasPassed));
        var user = new User { Name = "Solo" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var scheduled = await service.ScheduleDeletionAsync(user.Id, false);
        user.DeletionScheduledAt = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        var result = await service.CancelDeletionByTokenAsync(scheduled.Data!.CancelToken!);

        result.ErrorMessage.Should().Be("invalid_or_expired_token");
        user.DeletionScheduledAt.Should().NotBeNull();
    }

    [Test]
    public async Task CancelDeletion_ReturnsFailure_WhenNothingIsScheduled()
    {
        await using var db = TestDbContextFactory.CreateInMemoryContext(nameof(CancelDeletion_ReturnsFailure_WhenNothingIsScheduled));
        var user = new User { Name = "Solo" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await CreateService(db).CancelDeletionAsync(user.Id);

        result.ErrorMessage.Should().Be("not_scheduled");
    }
}
