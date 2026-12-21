using Friendout.Domain.Context;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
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
    private User _organizer = null!;
    private User _friend = null!;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [SetUp]
    public void SetUp()
    {
        _db = TestDbContextFactory.CreateInMemoryContext(Guid.NewGuid().ToString());
        _files = new ProposalFakeFileService();
        _service = new ProposalService(_db, _files, NullLogger<ProposalService>.Instance);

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
        result.ErrorMessage.Should().Contain("Image invalide");
        _files.Saved.Should().ContainSingle();
        _files.Deleted.Should().Equal(_files.Saved);
        (await _db.Proposals.CountAsync()).Should().Be(0);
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
