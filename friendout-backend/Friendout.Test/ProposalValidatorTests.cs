using Friendout.Domain.Constants;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Utils;
using FluentAssertions;
using NUnit.Framework;

namespace Friendout.Test;

public class ProposalValidatorTests
{
    private static readonly DateTime Now = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    private static CreateProposalDto ValidInput() => new()
    {
        Title = "Bowling",
        Description = "Une partie entre amis",
        WindowStart = new DateOnly(2027, 1, 4),
        WindowEnd = new DateOnly(2027, 1, 17)
    };

    private static FileUpload FakeImage() => new()
    {
        FileName = "a.webp",
        ContentType = "image/webp",
        Length = 1,
        Stream = Stream.Null
    };

    [Test]
    public void ValidateForCreation_AcceptsAValidProposal()
    {
        ProposalValidator.ValidateForCreation(ValidInput(), Now).Should().BeNull();
    }

    [Test]
    public void Validate_RejectsMissingOrTooLongTitle()
    {
        var input = ValidInput();
        input.Title = "  ";
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();

        input.Title = new string('a', ValidationLimits.MaxNameLength + 1);
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();
    }

    [Test]
    public void Validate_AcceptsAnEmptyDescription()
    {
        var input = ValidInput();
        input.Description = "";
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();
    }

    [Test]
    public void Validate_ChecksTheExcludedDays()
    {
        var input = ValidInput();
        input.ExcludedDays = [input.WindowStart.AddDays(1), input.WindowEnd];
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.ExcludedDays = [input.WindowStart.AddDays(-1)];
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_excluded_day_outside_window");

        input.ExcludedDays = [input.WindowEnd.AddDays(1)];
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_excluded_day_outside_window");
    }

    [Test]
    public void Validate_RejectsExcludingEveryDayOfTheWindow()
    {
        var input = ValidInput();
        input.WindowEnd = input.WindowStart.AddDays(2);
        input.ExcludedDays = [input.WindowStart, input.WindowStart.AddDays(1), input.WindowEnd];
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_all_days_excluded");

        // Listing the same day twice does not count twice.
        input.ExcludedDays = [input.WindowStart, input.WindowStart, input.WindowEnd];
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();
    }

    [Test]
    public void Validate_RejectsUnsetWindowWithItsOwnMessage()
    {
        var input = ValidInput();
        input.WindowStart = default;
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_window_invalid");
    }

    [Test]
    public void Validate_RejectsWindowEndingBeforeItStarts()
    {
        var input = ValidInput();
        input.WindowEnd = input.WindowStart.AddDays(-1);
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();
    }

    [Test]
    public void Validate_AcceptsAOneDayWindowAndRejectsATooLongOne()
    {
        var input = ValidInput();
        input.WindowEnd = input.WindowStart;
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.WindowEnd = input.WindowStart.AddDays(ValidationLimits.MaxProposalWindowDays - 1);
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.WindowEnd = input.WindowStart.AddDays(ValidationLimits.MaxProposalWindowDays);
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();
    }

    [Test]
    public void ValidateForCreation_RejectsAWindowStartingInThePastButToleratesYesterday()
    {
        var input = ValidInput();
        input.WindowStart = new DateOnly(2026, 12, 19);
        input.WindowEnd = new DateOnly(2026, 12, 30);
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.WindowStart = new DateOnly(2026, 12, 18);
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();
    }

    [Test]
    public void Validate_AllowsAPastWindowOnUpdate()
    {
        var input = ValidInput();
        input.WindowStart = new DateOnly(2020, 1, 1);
        input.WindowEnd = new DateOnly(2020, 1, 10);
        ProposalValidator.Validate(input).Should().BeNull();
    }

    [Test]
    public void ValidateForCreation_ChecksTheResponseDeadline()
    {
        var input = ValidInput();

        input.ResponseDeadline = new DateTime(2027, 1, 1, 18, 0, 0, DateTimeKind.Utc);
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.ResponseDeadline = Now.AddDays(-1);
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();

        input.ResponseDeadline = new DateTime(2027, 1, 18, 8, 0, 0, DateTimeKind.Utc);
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();
    }

    [Test]
    public void ValidateForCreation_RejectsADeadlineOnTheFirstDay()
    {
        var input = ValidInput();

        input.ResponseDeadline = input.WindowStart.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);

        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_deadline_after_window");
    }

    [Test]
    public void ValidateForCreation_RejectsADeadlineBeyondTheMaximumLifetime()
    {
        var input = ValidInput();
        input.WindowStart = new DateOnly(2027, 2, 10);
        input.WindowEnd = new DateOnly(2027, 2, 10);

        input.ResponseDeadline = Now.AddDays(ProposalPolicy.MaxResponseDeadlineDays);
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.ResponseDeadline = Now.AddDays(ProposalPolicy.MaxResponseDeadlineDays).AddMinutes(1);
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_deadline_too_far");
    }

    [Test]
    public void ValidateForCreation_RejectsAWindowThatEndsInThePast()
    {
        var input = ValidInput();
        input.WindowStart = new DateOnly(2026, 12, 10);
        input.WindowEnd = new DateOnly(2026, 12, 15);

        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_window_end_past");
    }

    [Test]
    public void Validate_AcceptsAHttpsLinkAndRejectsUnsafeOnes()
    {
        var input = ValidInput();
        input.LinkUrl = "https://www.komoot.com/tour/123456";
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.LinkUrl = "javascript:alert(1)";
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("proposal.error_link_protocol");
    }

    [Test]
    public void Validate_RejectsMoreThanOneLocalisationType()
    {
        var input = ValidInput();
        input.Address = "Rue de la Gare 1, Namur";
        input.MapLink = "https://maps.google.com/?q=namur";
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();
    }

    [Test]
    public void Validate_RejectsUnsafeLocalisationUrls()
    {
        var input = ValidInput();
        input.MapLink = "javascript:alert(1)";
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("localisation.error_url_protocol");

        input = ValidInput();
        input.VirtualUrl = "https://evil.com/room";
        ProposalValidator.ValidateForCreation(input, Now).Should().Be("localisation.error_url_protocol");
    }

    [Test]
    public void ValidateForCreation_CapsTheNumberOfImages()
    {
        var input = ValidInput();
        input.Images = Enumerable.Range(0, ValidationLimits.MaxProposalImages).Select(_ => FakeImage()).ToList();
        ProposalValidator.ValidateForCreation(input, Now).Should().BeNull();

        input.Images.Add(FakeImage());
        ProposalValidator.ValidateForCreation(input, Now).Should().NotBeNull();
    }

    private static readonly DateOnly Start = new(2027, 1, 4);
    private static readonly DateOnly End = new(2027, 1, 17);

    private static ProposalAvailabilityDayDto Day(DateOnly date, DayPart parts = DayPart.WholeDay)
        => new() { Date = date, DayParts = parts };

    [Test]
    public void ValidateAvailabilities_AcceptsWholeDaysSubsetsAndAnEmptyAnswer()
    {
        ProposalValidator.ValidateAvailabilities(Start, End, []).Should().BeNull();

        var days = new[]
        {
            Day(Start),
            Day(Start.AddDays(1), DayPart.Evening),
            Day(End, DayPart.Morning | DayPart.Afternoon)
        };
        ProposalValidator.ValidateAvailabilities(Start, End, days).Should().BeNull();
    }

    [Test]
    public void ValidateAvailabilities_RejectsDaysOutsideTheWindow()
    {
        ProposalValidator.ValidateAvailabilities(Start, End, [Day(Start.AddDays(-1))]).Should().NotBeNull();
        ProposalValidator.ValidateAvailabilities(Start, End, [Day(End.AddDays(1))]).Should().NotBeNull();
    }

    [Test]
    public void ValidateAvailabilities_RejectsExcludedDays()
    {
        var excluded = new[] { Start.AddDays(2) };

        ProposalValidator.ValidateAvailabilities(Start, End, [Day(Start.AddDays(1))], excluded).Should().BeNull();
        ProposalValidator.ValidateAvailabilities(Start, End, [Day(Start.AddDays(2))], excluded)
            .Should().Be("proposal.error_day_excluded");
    }

    [Test]
    public void ValidateAvailabilities_RejectsTheSameDayTwice()
    {
        ProposalValidator.ValidateAvailabilities(Start, End, [Day(Start), Day(Start, DayPart.Evening)]).Should().NotBeNull();
    }

    [TestCase(DayPart.None)]
    [TestCase((DayPart)8)]
    [TestCase((DayPart)15)]
    public void ValidateAvailabilities_RejectsInvalidDayParts(DayPart parts)
    {
        ProposalValidator.ValidateAvailabilities(Start, End, [Day(Start, parts)]).Should().NotBeNull();
    }
}
