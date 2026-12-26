using System.Security.Claims;
using FluentAssertions;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Options;
using Friendout.Infrastructure.Services;
using Friendout.Mcp;
using Friendout.Mcp.Tools;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol;

namespace Friendout.Test;

public class ProposalToolsTests
{
    private FriendoutDbContext _db = null!;
    private ProposalTools _tools = null!;
    private McpWriteThrottle _throttle = null!;
    private User _organizer = null!;
    private User _friend = null!;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [SetUp]
    public void SetUp()
    {
        _db = TestDbContextFactory.CreateInMemoryContext(Guid.NewGuid().ToString());
        var service = new ProposalService(
            _db,
            new NoFileService(),
            new NoDispatcher(),
            new NoopActivitiesHubNotifier(),
            Microsoft.Extensions.Options.Options.Create(new AppOptions { Url = "http://localhost" }),
            NullLogger<ProposalService>.Instance);
        _throttle = new McpWriteThrottle();
        _tools = new ProposalTools(service, _throttle);

        _organizer = new User { Name = "Thomas" };
        _friend = new User { Name = "Lea" };
        _db.Users.AddRange(_organizer, _friend);
        _db.SaveChanges();
    }

    [TearDown]
    public void TearDown()
    {
        _throttle.Dispose();
        _db.Dispose();
    }

    private static ClaimsPrincipal As(User user)
        => new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id)], "test"));

    private static string Day(int offset) => Today.AddDays(offset).ToString("yyyy-MM-dd");

    private Task<McpCreatedProposal> CreateAsync()
        => _tools.CreateProposal(As(_organizer), "Bowling", "Une partie entre amis", Day(7), Day(20));

    [Test]
    public void ProposalScopes_AreNotGrantedByTheOlderScopes()
    {
        // A token created before these scopes existed had the six older ones and must not gain them.
        var oldAll = McpTokenScopes.ReadActivities | McpTokenScopes.CreateActivities |
                     McpTokenScopes.JoinActivities | McpTokenScopes.UpdateActivities |
                     McpTokenScopes.ReadEquipmentLists | McpTokenScopes.WriteEquipmentLists;

        oldAll.HasFlag(McpTokenScopes.ReadProposals).Should().BeFalse();
        oldAll.HasFlag(McpTokenScopes.CreateProposals).Should().BeFalse();
        oldAll.HasFlag(McpTokenScopes.AnswerProposals).Should().BeFalse();
    }

    [Test]
    public async Task CreateThenSearch_ReturnsTheProposalWithADefaultDeadline()
    {
        var created = await CreateAsync();

        created.ResponseDeadlineUtc.Kind.Should().Be(DateTimeKind.Utc);
        var found = (await _tools.SearchProposals(As(_friend))).Should().ContainSingle().Subject;
        found.Id.Should().Be(created.Id);
        found.Organizer.Should().Be("Thomas");
        found.IsOrganizer.Should().BeFalse();
        found.MyInterest.Should().BeNull();
    }

    [Test]
    public async Task FullFlow_InterestAvailabilitiesAndBestDates()
    {
        var created = await CreateAsync();
        var d1 = Day(8);

        await _tools.SetProposalInterest(As(_friend), created.Id, true);
        await _tools.SubmitProposalAvailabilities(As(_organizer), created.Id, [new McpProposalDayInput(d1)]);
        var answered = await _tools.SubmitProposalAvailabilities(
            As(_friend), created.Id, [new McpProposalDayInput(d1, "Evening")]);

        answered.MyAvailabilitiesGiven.Should().BeTrue();

        var best = (await _tools.GetProposalBestDates(As(_organizer), created.Id)).Should().ContainSingle().Subject;
        best.Date.Should().Be(d1);
        best.DayParts.Should().Be("Evening");
        best.Available.Should().BeEquivalentTo("Thomas", "Lea");
    }

    [Test]
    public async Task ServiceErrorKeys_AreTurnedIntoPlainEnglish()
    {
        var created = await CreateAsync();

        var act = () => _tools.GetProposalBestDates(As(_friend), created.Id);

        (await act.Should().ThrowAsync<McpException>())
            .Which.Message.Should().Be("Only the organizer of the proposal can do this.");
    }

    [Test]
    public async Task InvalidDayFormats_AreRefusedWithAHelpfulMessage()
    {
        var created = await CreateAsync();
        await _tools.SetProposalInterest(As(_friend), created.Id, true);

        var badDate = () => _tools.SubmitProposalAvailabilities(As(_friend), created.Id, [new McpProposalDayInput("09/01/2027")]);
        var badParts = () => _tools.SubmitProposalAvailabilities(As(_friend), created.Id, [new McpProposalDayInput(Day(8), "7")]);

        (await badDate.Should().ThrowAsync<McpException>()).Which.Message.Should().Contain("yyyy-MM-dd");
        (await badParts.Should().ThrowAsync<McpException>()).Which.Message.Should().Contain("Morning");
    }

    [Test]
    public async Task Create_WithADeadlineWithoutOffset_IsRefused()
    {
        var act = () => _tools.CreateProposal(
            As(_organizer), "Bowling", "Une partie entre amis", Day(7), Day(20), responseDeadline: "2027-01-05T18:00:00");

        (await act.Should().ThrowAsync<McpException>()).Which.Message.Should().Contain("offset");
    }

    /// <summary>The tools under test never notify anyone.</summary>
    private sealed class NoDispatcher : INotificationDispatcher
    {
        public Task DispatchNotificationAsync(Guid userId, NotificationType type, Dictionary<string, string> data)
            => Task.CompletedTask;
    }

    /// <summary>The tools under test never upload images.</summary>
    private sealed class NoFileService : IFileService
    {
        public Task<string> SaveFileAsync(FileUpload fileUpload, FileCategory fileCategory) => throw new NotSupportedException();
        public Task DeleteFileAsync(string fileName, FileCategory fileCategory) => Task.CompletedTask;
        public string GetFilePath(string fileName, FileCategory category) => fileName;
        public string GetFileUrl(string fileName, FileCategory category) => fileName;
    }
}
