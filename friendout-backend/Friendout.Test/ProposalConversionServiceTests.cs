using FluentAssertions;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Options;
using Friendout.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Friendout.Test;

public class ProposalConversionServiceTests
{
    private FriendoutDbContext _db = null!;
    private ProposalService _proposals = null!;
    private ProposalConversionService _conversion = null!;
    private RecordingDispatcher _notifications = null!;
    private User _organizer = null!;
    private User _available = null!;
    private User _busy = null!;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
    private static DateOnly Chosen => Today.AddDays(10);
    private static DateTime At(DateOnly date) => date.ToDateTime(new TimeOnly(19, 0), DateTimeKind.Utc);

    [SetUp]
    public void SetUp()
    {
        _db = TestDbContextFactory.CreateInMemoryContext(Guid.NewGuid().ToString());
        var files = new NoFiles();

        // Creating an activity never uses the dispatcher, the scope factory or the geocoding
        // (no Maps link here), hence the nulls.
        var activities = new ActivityService(
            _db,
            TestLogger<ActivityService>.Instance,
            files,
            null!,
            new NoopActivitiesHubNotifier(),
            null!,
            Microsoft.Extensions.Options.Options.Create(new AppOptions { Url = "http://localhost" }),
            null!);

        _proposals = new ProposalService(
            _db,
            files,
            new RecordingDispatcher(),
            new NoopActivitiesHubNotifier(),
            Microsoft.Extensions.Options.Options.Create(new AppOptions { Url = "http://localhost" }),
            NullLogger<ProposalService>.Instance);
        _notifications = new RecordingDispatcher();
        _conversion = new ProposalConversionService(
            _db,
            activities,
            files,
            _notifications,
            new NoopActivitiesHubNotifier(),
            Microsoft.Extensions.Options.Options.Create(new AppOptions { Url = "http://localhost" }),
            NullLogger<ProposalConversionService>.Instance);

        _organizer = new User { Name = "Thomas" };
        _available = new User { Name = "Lea" };
        _busy = new User { Name = "Sam" };
        _db.Users.AddRange(_organizer, _available, _busy);
        _db.SaveChanges();
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private async Task<string> CreateProposalAsync(List<DateOnly>? excludedDays = null)
    {
        var dto = new CreateProposalDto
        {
            Title = "Bowling",
            Description = "Une partie entre amis",
            WindowStart = Today,
            WindowEnd = Today.AddDays(20),
            LinkUrl = "https://example.com/bowling"
        };
        if (excludedDays is not null)
            dto.ExcludedDays = excludedDays;

        var result = await _proposals.CreateProposalAsync(dto, _organizer.Id);
        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        return result.Data.Id;
    }

    private async Task AnswerAsync(string proposalId, User user, DateOnly day)
    {
        await _proposals.SetInterestAsync(proposalId, user.Id, true);
        await _proposals.SubmitAvailabilitiesAsync(
            proposalId, user.Id, [new ProposalAvailabilityDayDto { Date = day, DayParts = DayPart.WholeDay }]);
    }

    private static ConvertProposalDto Details(DateOnly date, DateTime startAt) => new() { Date = date, StartAt = startAt };

    [Test]
    public async Task Convert_CreatesTheActivityAndRegistersTheInterestedPeople()
    {
        var proposalId = await CreateProposalAsync();
        await AnswerAsync(proposalId, _available, Chosen);
        await AnswerAsync(proposalId, _busy, Chosen.AddDays(1));

        var result = await _conversion.ConvertAsync(proposalId, _organizer.Id, Details(Chosen, At(Chosen)));

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var activity = await _db.Activities.SingleAsync();
        activity.Title.Should().Be("Bowling");
        activity.StartAt.Should().Be(At(Chosen));
        activity.Description.Should().EndWith("https://example.com/bowling");

        var statuses = await _db.UserParticipation.ToDictionaryAsync(p => p.UserId, p => p.Status);
        statuses[_organizer.Id].Should().Be(ParticipationStatus.Participating);
        statuses[_available.Id].Should().Be(ParticipationStatus.Participating);
        statuses[_busy.Id].Should().Be(ParticipationStatus.Maybe);

        var proposal = await _db.Proposals.SingleAsync();
        proposal.Status.Should().Be(ProposalStatus.Converted);
        proposal.ConvertedActivityId.Should().Be(activity.Id);
    }

    [Test]
    public async Task Convert_NotifiesTheInterestedPeopleButNotTheOrganizer()
    {
        var proposalId = await CreateProposalAsync();
        await AnswerAsync(proposalId, _available, Chosen);
        await AnswerAsync(proposalId, _busy, Chosen.AddDays(1));

        await _conversion.ConvertAsync(proposalId, _organizer.Id, Details(Chosen, At(Chosen)));

        _notifications.Sent.Should().OnlyContain(n => n.Type == NotificationType.ProposalConfirmed);
        _notifications.Sent.Select(n => n.UserId.ToString()).Should().BeEquivalentTo(_available.Id, _busy.Id);
    }

    [Test]
    public async Task Convert_WithoutDescription_AsksForOne()
    {
        // A description is optional on a proposal but required on an activity.
        var created = await _proposals.CreateProposalAsync(
            new CreateProposalDto { Title = "Bowling", Description = "", WindowStart = Today, WindowEnd = Today.AddDays(20) },
            _organizer.Id);
        created.IsSuccess.Should().BeTrue(created.ErrorMessage);

        var details = Details(Chosen, At(Chosen));

        var refused = await _conversion.ConvertAsync(created.Data.Id, _organizer.Id, details);
        refused.ErrorMessage.Should().Be("proposal.error_description_required");

        details.Description = "Une partie entre amis";
        var result = await _conversion.ConvertAsync(created.Data.Id, _organizer.Id, details);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        (await _db.Activities.SingleAsync()).Description.Should().Be("Une partie entre amis");
    }

    [Test]
    public async Task Convert_RefusesACapBelowThePeopleAvailable()
    {
        var proposalId = await CreateProposalAsync();
        await AnswerAsync(proposalId, _available, Chosen);
        var details = Details(Chosen, At(Chosen));
        details.MaxParticipants = 1;

        var result = await _conversion.ConvertAsync(proposalId, _organizer.Id, details);

        result.ErrorMessage.Should().Be("proposal.error_max_participants_too_low");
        _db.Activities.Should().BeEmpty();
    }

    [Test]
    public async Task Convert_IsRefusedToSomeoneElseThanTheOrganizer()
    {
        var proposalId = await CreateProposalAsync();

        var result = await _conversion.ConvertAsync(proposalId, _available.Id, Details(Chosen, At(Chosen)));

        result.ErrorMessage.Should().Be("proposal.error_not_organizer");
        _db.Activities.Should().BeEmpty();
    }

    [Test]
    public async Task Convert_CannotBeDoneTwice()
    {
        var proposalId = await CreateProposalAsync();
        await _conversion.ConvertAsync(proposalId, _organizer.Id, Details(Chosen, At(Chosen)));

        var result = await _conversion.ConvertAsync(proposalId, _organizer.Id, Details(Chosen, At(Chosen)));

        result.ErrorMessage.Should().Be("proposal.error_closed");
        _db.Activities.Should().ContainSingle();
    }

    [Test]
    public async Task Convert_IsRefusedOnAnExcludedDay()
    {
        var proposalId = await CreateProposalAsync([Chosen]);

        var result = await _conversion.ConvertAsync(proposalId, _organizer.Id, Details(Chosen, At(Chosen)));

        result.ErrorMessage.Should().Be("proposal.error_day_excluded");
    }

    [Test]
    public async Task Convert_WhenTheStartIsPast_LeavesTheProposalOpen()
    {
        var proposalId = await CreateProposalAsync();

        var result = await _conversion.ConvertAsync(proposalId, _organizer.Id, Details(Today, DateTime.UtcNow.AddHours(-2)));

        result.IsSuccess.Should().BeFalse();
        _db.Activities.Should().BeEmpty();
        (await _db.Proposals.SingleAsync()).Status.Should().Be(ProposalStatus.Open);
    }

    private sealed class RecordingDispatcher : INotificationDispatcher
    {
        public List<(Guid UserId, NotificationType Type)> Sent { get; } = [];

        public Task DispatchNotificationAsync(Guid userId, NotificationType type, Dictionary<string, string> data)
        {
            Sent.Add((userId, type));
            return Task.CompletedTask;
        }
    }

    private sealed class NoFiles : IFileService
    {
        public Task<string> SaveFileAsync(FileUpload fileUpload, FileCategory fileCategory) => Task.FromResult("file.webp");
        public Task DeleteFileAsync(string fileName, FileCategory fileCategory) => Task.CompletedTask;
        public string GetFilePath(string fileName, FileCategory category) => fileName;
        public string GetFileUrl(string fileName, FileCategory category) => $"/uploads/{fileName}";
    }
}
