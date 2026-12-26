using Friendout.Domain.Constants;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Options;
using Friendout.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Friendout.Test;

public class ProposalServiceTests
{
    private FriendoutDbContext _db = null!;
    private ProposalFakeFileService _files = null!;
    private ProposalService _service = null!;
    private RecordingDispatcher _notifications = null!;
    private NoopActivitiesHubNotifier _hub = null!;
    private User _organizer = null!;
    private User _friend = null!;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [SetUp]
    public void SetUp()
    {
        _db = TestDbContextFactory.CreateInMemoryContext(Guid.NewGuid().ToString());
        _files = new ProposalFakeFileService();
        _notifications = new RecordingDispatcher();
        _hub = new NoopActivitiesHubNotifier();
        _service = new ProposalService(
            _db,
            _files,
            _notifications,
            _hub,
            Microsoft.Extensions.Options.Options.Create(new AppOptions { Url = "http://localhost" }),
            NullLogger<ProposalService>.Instance);

        _organizer = new User { Name = "Thomas" };
        _friend = new User { Name = "Lea" };
        _db.Users.AddRange(_organizer, _friend);
        _db.SaveChanges();
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private static CreateProposalDto ValidDto() => new()
    {
        Title = "Bowling",
        Description = "Une partie entre amis",
        WindowStart = Today.AddDays(7),
        WindowEnd = Today.AddDays(20)
    };

    private static FileUpload Upload(string name) => new()
    {
        FileName = name,
        ContentType = "image/webp",
        Length = 1,
        Stream = Stream.Null
    };

    private async Task<ProposalDto> CreateAsync(CreateProposalDto? dto = null)
    {
        var result = await _service.CreateProposalAsync(dto ?? ValidDto(), _organizer.Id);
        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        return result.Data;
    }

    private static ProposalAvailabilityDayDto Day(DateOnly date, DayPart parts = DayPart.WholeDay)
        => new() { Date = date, DayParts = parts };

    // ---- Create ----

    [Test]
    public async Task Create_SavesTheProposalAndMakesTheOrganizerInterested()
    {
        var proposal = await CreateAsync();

        proposal.Status.Should().Be(ProposalStatus.Open);
        proposal.CreatedBy.Should().Be("Thomas");
        proposal.IsOrganizer.Should().BeTrue();
        proposal.MyInterest.Should().BeTrue();
        proposal.InterestedCount.Should().Be(1);
        proposal.AnsweredCount.Should().Be(0);
        proposal.Participants.Should().ContainSingle(p => p.Username == "Thomas" && !p.HasSubmittedAvailability);
    }

    [Test]
    public async Task Create_StoresTheImagesInTheGivenOrder()
    {
        var dto = ValidDto();
        dto.Images = [Upload("a.webp"), Upload("b.webp"), Upload("c.webp")];

        var proposal = await CreateAsync(dto);

        proposal.Images.Select(i => i.AltText).Should().Equal("a.webp", "b.webp", "c.webp");
        _files.Saved.Should().HaveCount(3);
    }

    [Test]
    public async Task Create_StoresTheExcludedDaysAndRefusesAnswersOnThem()
    {
        var dto = ValidDto();
        var excluded = dto.WindowStart.AddDays(2);
        dto.ExcludedDays = [excluded, excluded];

        var proposal = await CreateAsync(dto);

        proposal.ExcludedDays.Should().Equal(excluded);

        var refused = await _service.SubmitAvailabilitiesAsync(proposal.Id, _organizer.Id, [Day(excluded)]);
        refused.IsSuccess.Should().BeFalse();
        refused.ErrorMessage.Should().Be("proposal.error_day_excluded");

        var accepted = await _service.SubmitAvailabilitiesAsync(proposal.Id, _organizer.Id, [Day(dto.WindowStart)]);
        accepted.IsSuccess.Should().BeTrue(accepted.ErrorMessage);
    }

    [Test]
    public async Task Create_StoresTheOptionalPlace()
    {
        var dto = ValidDto();
        dto.Address = "Rue de la Gare 1, Namur";

        var proposal = await CreateAsync(dto);

        proposal.Localisation.Should().NotBeNull();
        proposal.Localisation!.Type.Should().Be(LocalisationType.Address);
        proposal.Localisation.DisplayName.Should().Be("Rue de la Gare 1, Namur");
    }

    [Test]
    public async Task Create_WithInvalidInput_FailsAndSavesNothing()
    {
        var dto = ValidDto();
        dto.Title = " ";
        dto.Images = [Upload("a.webp")];

        var result = await _service.CreateProposalAsync(dto, _organizer.Id);

        result.IsSuccess.Should().BeFalse();
        (await _db.Proposals.CountAsync()).Should().Be(0);
        _files.Saved.Should().BeEmpty();
    }

    [Test]
    public async Task Create_WithABadImage_FailsAndRemovesTheFilesAlreadyWritten()
    {
        var dto = ValidDto();
        dto.Images = [Upload("a.webp"), Upload("bad.exe"), Upload("c.webp")];

        var result = await _service.CreateProposalAsync(dto, _organizer.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("proposal.error_image_invalid");
        _files.Saved.Should().ContainSingle();
        _files.Deleted.Should().Equal(_files.Saved);
        (await _db.Proposals.CountAsync()).Should().Be(0);
    }

    [Test]
    public async Task Create_WithoutDeadline_DefaultsToTwoWeeksFromNow()
    {
        var dto = ValidDto();
        dto.WindowStart = Today.AddDays(30);
        dto.WindowEnd = Today.AddDays(40);

        var proposal = await CreateAsync(dto);

        proposal.ResponseDeadline.Should().BeCloseTo(
            DateTime.UtcNow.AddDays(ProposalPolicy.DefaultResponseDeadlineDays), TimeSpan.FromMinutes(1));
    }

    [Test]
    public async Task Create_WithoutDeadline_StopsTheDayBeforeTheWindow()
    {
        var dto = ValidDto();

        var proposal = await CreateAsync(dto);

        DateOnly.FromDateTime(proposal.ResponseDeadline).Should().Be(dto.WindowStart.AddDays(-1));
    }

    [Test]
    public async Task Create_WithoutDeadline_StartingToday_ClosesTonight()
    {
        var dto = ValidDto();
        dto.WindowStart = Today;
        dto.WindowEnd = Today.AddDays(10);

        var proposal = await CreateAsync(dto);

        DateOnly.FromDateTime(proposal.ResponseDeadline).Should().Be(Today);
    }

    [Test]
    public async Task Create_WithoutDeadline_NeverGoesBeyondTheEndOfTheWindow()
    {
        var dto = ValidDto();
        dto.WindowStart = Today;
        dto.WindowEnd = Today;

        var proposal = await CreateAsync(dto);

        DateOnly.FromDateTime(proposal.ResponseDeadline).Should().Be(dto.WindowEnd);
    }

    [Test]
    public async Task Create_KeepsAnExplicitDeadline()
    {
        var dto = ValidDto();
        var wanted = DateTime.UtcNow.AddDays(5);
        dto.ResponseDeadline = wanted;

        var proposal = await CreateAsync(dto);

        proposal.ResponseDeadline.Should().BeCloseTo(wanted, TimeSpan.FromSeconds(1));
    }

    // ---- Deadline ----

    private async Task PassTheDeadlineAsync(string proposalId, int daysAgo = 1)
    {
        var entity = await _db.Proposals.SingleAsync(p => p.Id == proposalId);
        entity.ResponseDeadline = DateTime.UtcNow.AddDays(-daysAgo);
        await _db.SaveChangesAsync();
    }

    [Test]
    public async Task AfterTheDeadline_ParticipantsCannotAnswerAnymore()
    {
        var created = await CreateAsync();
        await _service.SetInterestAsync(created.Id, _friend.Id, true);
        await PassTheDeadlineAsync(created.Id);

        var newcomer = new User { Name = "Paul" };
        _db.Users.Add(newcomer);
        await _db.SaveChangesAsync();

        (await _service.SetInterestAsync(created.Id, newcomer.Id, true)).IsSuccess.Should().BeFalse();
        (await _service.SubmitAvailabilitiesAsync(created.Id, _friend.Id, [Day(created.WindowStart)])).IsSuccess.Should().BeFalse();
    }

    [Test]
    public async Task AfterTheDeadline_TheOrganizerCanStillAnswer()
    {
        var created = await CreateAsync();
        await PassTheDeadlineAsync(created.Id);

        var result = await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, [Day(created.WindowStart)]);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
    }

    // ---- Expiration ----

    [Test]
    public async Task ExpireOverdue_ClosesOnlyProposalsPastTheGracePeriod()
    {
        var recent = await CreateAsync();
        var overdue = await CreateAsync();
        var stillOpen = await CreateAsync();
        await PassTheDeadlineAsync(recent.Id, ProposalPolicy.OrganizerGraceDays - 1);
        await PassTheDeadlineAsync(overdue.Id, ProposalPolicy.OrganizerGraceDays + 1);

        var count = await _service.ExpireOverdueProposalsAsync();

        count.Should().Be(1);
        (await _db.Proposals.SingleAsync(p => p.Id == overdue.Id)).Status.Should().Be(ProposalStatus.Expired);
        (await _db.Proposals.SingleAsync(p => p.Id == recent.Id)).Status.Should().Be(ProposalStatus.Open);
        (await _db.Proposals.SingleAsync(p => p.Id == stillOpen.Id)).Status.Should().Be(ProposalStatus.Open);
    }

    [Test]
    public async Task ExpireOverdue_IgnoresProposalsThatAreNotOpen()
    {
        var created = await CreateAsync();
        await PassTheDeadlineAsync(created.Id, ProposalPolicy.OrganizerGraceDays + 1);
        var entity = await _db.Proposals.SingleAsync();
        entity.Status = ProposalStatus.Canceled;
        await _db.SaveChangesAsync();

        (await _service.ExpireOverdueProposalsAsync()).Should().Be(0);
        (await _db.Proposals.SingleAsync()).Status.Should().Be(ProposalStatus.Canceled);
    }

    [Test]
    public async Task PurgeExpired_DeletesOldExpiredProposalsWithTheirImagesAndFiles()
    {
        var dto = ValidDto();
        dto.Images = [Upload("a.webp")];
        var old = await CreateAsync(dto);
        var recent = await CreateAsync();

        var oldEntity = await _db.Proposals.SingleAsync(p => p.Id == old.Id);
        oldEntity.Status = ProposalStatus.Expired;
        oldEntity.UpdatedAt = DateTime.UtcNow.AddDays(-(ProposalPolicy.ExpiredRetentionDays + 1));
        var recentEntity = await _db.Proposals.SingleAsync(p => p.Id == recent.Id);
        recentEntity.Status = ProposalStatus.Expired;
        recentEntity.UpdatedAt = DateTime.UtcNow.AddDays(-1);
        await _db.SaveChangesAsync();

        var count = await _service.PurgeExpiredProposalsAsync();

        count.Should().Be(1);
        (await _db.Proposals.Select(p => p.Id).ToListAsync()).Should().Equal(recent.Id);
        (await _db.Images.CountAsync()).Should().Be(0);
        _files.Deleted.Should().BeEquivalentTo(_files.Saved);
    }

    // ---- Interest ----

    [Test]
    public async Task SetInterest_AddsTheUserToTheParticipants()
    {
        var created = await CreateAsync();

        var result = await _service.SetInterestAsync(created.Id, _friend.Id, true);

        result.IsSuccess.Should().BeTrue();
        result.Data.MyInterest.Should().BeTrue();
        result.Data.InterestedCount.Should().Be(2);
        result.Data.IsOrganizer.Should().BeFalse();
    }

    [Test]
    public async Task SetInterest_Declining_DiscardsTheAvailabilitiesAndTheSubmission()
    {
        var created = await CreateAsync();
        await _service.SetInterestAsync(created.Id, _friend.Id, true);
        await _service.SubmitAvailabilitiesAsync(created.Id, _friend.Id, [Day(created.WindowStart)]);

        var result = await _service.SetInterestAsync(created.Id, _friend.Id, false);

        result.IsSuccess.Should().BeTrue();
        result.Data.MyInterest.Should().BeFalse();
        result.Data.MyAvailabilities.Should().BeEmpty();
        result.Data.MyAvailabilitySubmittedAt.Should().BeNull();
        result.Data.InterestedCount.Should().Be(1);
        (await _db.ProposalAvailabilities.CountAsync()).Should().Be(0);
    }

    [Test]
    public async Task SetInterest_TheOrganizerCannotDecline()
    {
        var created = await CreateAsync();

        var result = await _service.SetInterestAsync(created.Id, _organizer.Id, false);

        result.IsSuccess.Should().BeFalse();
    }

    [Test]
    public async Task SetInterest_OnAProposalThatIsNotOpen_Fails()
    {
        var created = await CreateAsync();
        var entity = await _db.Proposals.SingleAsync();
        entity.Status = ProposalStatus.Canceled;
        await _db.SaveChangesAsync();

        var result = await _service.SetInterestAsync(created.Id, _friend.Id, true);

        result.IsSuccess.Should().BeFalse();
    }

    // ---- Availabilities ----

    [Test]
    public async Task SubmitAvailabilities_RequiresTheUserToBeInterested()
    {
        var created = await CreateAsync();

        var result = await _service.SubmitAvailabilitiesAsync(created.Id, _friend.Id, [Day(created.WindowStart)]);

        result.IsSuccess.Should().BeFalse();
    }

    [Test]
    public async Task SubmitAvailabilities_StoresTheDaysAndReplacesThemOnResubmit()
    {
        var created = await CreateAsync();
        var d1 = created.WindowStart;
        var d2 = created.WindowStart.AddDays(1);
        var d3 = created.WindowStart.AddDays(2);

        var first = await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, [Day(d1), Day(d2, DayPart.Evening)]);
        first.IsSuccess.Should().BeTrue(first.ErrorMessage);
        first.Data.MyAvailabilitySubmittedAt.Should().NotBeNull();
        first.Data.AnsweredCount.Should().Be(1);

        var second = await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, [Day(d2), Day(d3, DayPart.Morning)]);
        second.IsSuccess.Should().BeTrue(second.ErrorMessage);

        second.Data.MyAvailabilities.Select(a => (a.Date, a.DayParts)).Should().Equal(
            (d2, DayPart.WholeDay),
            (d3, DayPart.Morning));
        (await _db.ProposalAvailabilities.CountAsync()).Should().Be(2);
    }

    [Test]
    public async Task SubmitAvailabilities_AnEmptyAnswerIsValidAndCountsAsAnswered()
    {
        var created = await CreateAsync();

        var result = await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, []);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        result.Data.MyAvailabilities.Should().BeEmpty();
        result.Data.MyAvailabilitySubmittedAt.Should().NotBeNull();
        result.Data.AnsweredCount.Should().Be(1);
    }

    [Test]
    public async Task SubmitAvailabilities_RejectsDaysOutsideTheWindow()
    {
        var created = await CreateAsync();

        var result = await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, [Day(created.WindowEnd.AddDays(1))]);

        result.IsSuccess.Should().BeFalse();
        (await _db.ProposalAvailabilities.CountAsync()).Should().Be(0);
    }

    // ---- Best dates ----

    [Test]
    public async Task GetBestDates_ReturnsTheDatesThatSuitTheMostPeople()
    {
        var created = await CreateAsync();
        var d1 = created.WindowStart;
        var d2 = created.WindowStart.AddDays(1);
        await _service.SetInterestAsync(created.Id, _friend.Id, true);
        await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, [Day(d1), Day(d2)]);
        await _service.SubmitAvailabilitiesAsync(created.Id, _friend.Id, [Day(d2)]);

        var result = await _service.GetBestDatesAsync(created.Id, _organizer.Id);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var best = result.Data.Should().ContainSingle().Subject;
        best.Date.Should().Be(d2);
        best.AvailableUsernames.Should().BeEquivalentTo("Thomas", "Lea");
    }

    [Test]
    public async Task GetBestDates_IsReservedToTheOrganizer()
    {
        var created = await CreateAsync();
        await _service.SetInterestAsync(created.Id, _friend.Id, true);

        var result = await _service.GetBestDatesAsync(created.Id, _friend.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("proposal.error_not_organizer");
    }

    [Test]
    public async Task GetBestDates_ListsPeopleWhoHaveNotAnsweredAsPending()
    {
        var created = await CreateAsync();
        await _service.SetInterestAsync(created.Id, _friend.Id, true);
        await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, [Day(created.WindowStart)]);
        var third = new User { Name = "Paul" };
        _db.Users.Add(third);
        await _db.SaveChangesAsync();
        await _service.SetInterestAsync(created.Id, third.Id, true);
        await _service.SubmitAvailabilitiesAsync(created.Id, third.Id, [Day(created.WindowStart)]);

        var result = await _service.GetBestDatesAsync(created.Id, _organizer.Id);

        var best = result.Data.Should().ContainSingle().Subject;
        best.PendingUsernames.Should().Equal("Lea");
        best.AvailableUsernames.Should().BeEquivalentTo("Thomas", "Paul");
    }

    // ---- Update ----

    private static UpdateProposalDto UpdateOf(ProposalDto proposal) => new()
    {
        Title = proposal.Title,
        Description = proposal.Description,
        WindowStart = proposal.WindowStart,
        WindowEnd = proposal.WindowEnd
    };

    [Test]
    public async Task Update_ChangesTheFieldsAndThePlace()
    {
        var dto = ValidDto();
        dto.Address = "Rue de la Gare 1, Namur";
        var created = await CreateAsync(dto);
        var update = UpdateOf(created);
        update.Title = "Laser game";
        update.Address = "Place d'Armes 2, Namur";

        var result = await _service.UpdateProposalAsync(created.Id, update, _organizer.Id);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        result.Data.Title.Should().Be("Laser game");
        result.Data.Localisation!.Address.Should().Be("Place d'Armes 2, Namur");
        (await _db.Localisations.CountAsync()).Should().Be(1);
    }

    [Test]
    public async Task Update_DropsOnlyTheAvailabilitiesThatAreNoLongerPossible()
    {
        var created = await CreateAsync();
        var kept = created.WindowStart;
        var excluded = created.WindowStart.AddDays(1);
        var outside = created.WindowEnd;
        await _service.SubmitAvailabilitiesAsync(created.Id, _organizer.Id, [Day(kept), Day(excluded), Day(outside)]);
        var update = UpdateOf(created);
        update.WindowEnd = created.WindowEnd.AddDays(-1);
        update.ExcludedDays = [excluded];

        var result = await _service.UpdateProposalAsync(created.Id, update, _organizer.Id);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        result.Data.ExcludedDays.Should().Equal(excluded);
        result.Data.MyAvailabilities.Select(a => a.Date).Should().Equal(kept);
        result.Data.MyAvailabilitySubmittedAt.Should().NotBeNull();
    }

    [Test]
    public async Task Update_RemovesAndAddsImages()
    {
        var dto = ValidDto();
        dto.Images = [Upload("a.webp"), Upload("b.webp")];
        var created = await CreateAsync(dto);
        var update = UpdateOf(created);
        update.RemovedImageIds = [created.Images[0].Id];
        update.Images = [Upload("c.webp")];

        var result = await _service.UpdateProposalAsync(created.Id, update, _organizer.Id);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        result.Data.Images.Select(i => i.AltText).Should().Equal("b.webp", "c.webp");
        (await _db.Images.CountAsync()).Should().Be(2);
        _files.Deleted.Should().Equal(_files.Saved[0]);
    }

    [Test]
    public async Task Update_AcceptsAWindowThatHasAlreadyBegunWhenItIsNotChanged()
    {
        var created = await CreateAsync();
        var entity = await _db.Proposals.SingleAsync();
        entity.WindowStart = Today.AddDays(-5);
        await _db.SaveChangesAsync();
        var update = UpdateOf(created);
        update.WindowStart = entity.WindowStart;

        var result = await _service.UpdateProposalAsync(created.Id, update, _organizer.Id);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
    }

    [Test]
    public async Task Update_IsReservedToTheOrganizer()
    {
        var created = await CreateAsync();

        var result = await _service.UpdateProposalAsync(created.Id, UpdateOf(created), _friend.Id);

        result.ErrorMessage.Should().Be("proposal.error_not_organizer");
    }

    [Test]
    public async Task Update_NotifiesTheInterestedPeopleWhenTheDaysChange()
    {
        var created = await CreateAsync();
        await _service.SetInterestAsync(created.Id, _friend.Id, true);
        var update = UpdateOf(created);
        update.ExcludedDays = [created.WindowStart];

        await _service.UpdateProposalAsync(created.Id, update, _organizer.Id);

        var sent = _notifications.Sent.Should().ContainSingle().Subject;
        sent.UserId.ToString().Should().Be(_friend.Id);
        sent.Type.Should().Be(NotificationType.ProposalModified);
        sent.Changes.Should().Contain("days were removed");
    }

    [Test]
    public async Task Update_OfTheTitleOnly_NotifiesNobody()
    {
        var created = await CreateAsync();
        await _service.SetInterestAsync(created.Id, _friend.Id, true);
        var update = UpdateOf(created);
        update.Title = "Laser game";

        var result = await _service.UpdateProposalAsync(created.Id, update, _organizer.Id);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        _notifications.Sent.Should().BeEmpty();
    }

    // ---- Real time ----

    [Test]
    public async Task EveryChange_IsAnnouncedToTheConnectedClients()
    {
        var created = await CreateAsync();
        await _service.SetInterestAsync(created.Id, _friend.Id, true);
        await _service.SubmitAvailabilitiesAsync(created.Id, _friend.Id, [Day(created.WindowStart)]);
        await _service.UpdateProposalAsync(created.Id, UpdateOf(created), _organizer.Id);
        await _service.DeleteProposalAsync(created.Id, _organizer.Id);

        _hub.ChangedProposals.Should().HaveCount(5).And.OnlyContain(id => id == created.Id);
    }

    // ---- Delete ----

    [Test]
    public async Task Delete_OnlyTheOrganizerCanDelete()
    {
        var created = await CreateAsync();

        var result = await _service.DeleteProposalAsync(created.Id, _friend.Id);

        result.IsSuccess.Should().BeFalse();
        (await _db.Proposals.CountAsync()).Should().Be(1);
    }

    [Test]
    public async Task Delete_RemovesTheProposalItsImagesItsFilesAndItsPlace()
    {
        var dto = ValidDto();
        dto.Address = "Rue de la Gare 1, Namur";
        dto.Images = [Upload("a.webp"), Upload("b.webp")];
        var created = await CreateAsync(dto);

        var result = await _service.DeleteProposalAsync(created.Id, _organizer.Id);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        (await _db.Proposals.CountAsync()).Should().Be(0);
        (await _db.Images.CountAsync()).Should().Be(0);
        (await _db.Localisations.CountAsync()).Should().Be(0);
        _files.Deleted.Should().BeEquivalentTo(_files.Saved);
    }

    // ---- List ----

    [Test]
    public async Task GetProposals_ReturnsOnlyOpenOnesAsSeenByTheUser()
    {
        await CreateAsync();
        var second = await CreateAsync();
        var entity = await _db.Proposals.SingleAsync(p => p.Id == second.Id);
        entity.Status = ProposalStatus.Canceled;
        await _db.SaveChangesAsync();

        var result = await _service.GetProposalsAsync(_friend.Id);

        result.IsSuccess.Should().BeTrue();
        var only = result.Data.Should().ContainSingle().Subject;
        only.IsOrganizer.Should().BeFalse();
        only.MyInterest.Should().BeNull();
    }

    [Test]
    public async Task GetProposalById_UnknownIdFails()
    {
        var result = await _service.GetProposalByIdAsync("nope", _friend.Id);

        result.IsSuccess.Should().BeFalse();
    }

    /// <summary>Records the notifications instead of sending them.</summary>
    private sealed class RecordingDispatcher : INotificationDispatcher
    {
        public List<(Guid UserId, NotificationType Type, string Changes)> Sent { get; } = new();

        public Task DispatchNotificationAsync(Guid userId, NotificationType type, Dictionary<string, string> data)
        {
            Sent.Add((userId, type, data.GetValueOrDefault("Changes", "")));
            return Task.CompletedTask;
        }
    }

    /// <summary>An in-memory <see cref="IFileService"/> that records what was saved and deleted.</summary>
    private sealed class ProposalFakeFileService : IFileService
    {
        public List<string> Saved { get; } = new();
        public List<string> Deleted { get; } = new();

        public Task<string> SaveFileAsync(FileUpload fileUpload, FileCategory fileCategory)
        {
            if (fileUpload.FileName.StartsWith("bad", StringComparison.Ordinal))
                throw new ArgumentException("type de fichier non autorise");

            var name = $"{Guid.NewGuid()}.webp";
            Saved.Add(name);
            return Task.FromResult(name);
        }

        public Task DeleteFileAsync(string fileName, FileCategory fileCategory)
        {
            Deleted.Add(fileName);
            return Task.CompletedTask;
        }

        public string GetFilePath(string fileName, FileCategory category) => $"/tmp/{fileName}";

        public string GetFileUrl(string fileName, FileCategory category) => $"/uploads/{fileName}";
    }
}
