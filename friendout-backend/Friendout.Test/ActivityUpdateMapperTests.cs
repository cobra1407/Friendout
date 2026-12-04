using FluentAssertions;
using Friendout.Domain.DTOs.Activity;
using Friendout.Domain.DTOs.Equipment;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.DTOs.SubActivity;
using Friendout.Domain.Enums;
using Friendout.Mcp.Tools;

namespace Friendout.Test;

public class ActivityUpdateMapperTests
{
    [Test]
    public void ToUpdateDto_WhenOnlyDescriptionChanges_KeepsEverythingElse()
    {
        var current = BuildActivity();

        var dto = ActivityUpdateMapper.ToUpdateDto(current, new ActivityChanges { Description = "New" });

        dto.Description.Should().Be("New");
        dto.Title.Should().Be("Bowling");
        dto.StartAt.Should().Be(current.StartAt);
        dto.Address.Should().Be("Main street 1");
        dto.MaxParticipants.Should().Be(8);
        dto.RequiredEquipmentNames.Should().Equal("Socks");
        dto.RemoveImage.Should().BeFalse();
        dto.SubActivities.Should().HaveCount(2);
        // Shared location: not copied. Own location: kept.
        dto.SubActivities[0].Address.Should().BeNull();
        dto.SubActivities[1].Address.Should().Be("Other street 2");
    }

    [Test]
    public void ToUpdateDto_WhenLocationChanges_ReplacesTheWholeLocation()
    {
        var dto = ActivityUpdateMapper.ToUpdateDto(
            BuildActivity(), new ActivityChanges { MapLink = "https://maps.google.com/?q=B" });

        dto.MapLink.Should().Be("https://maps.google.com/?q=B");
        dto.Address.Should().BeNull();
    }

    [Test]
    public void ToUpdateDto_WhenLimitRemoved_SetsItToNull()
    {
        var dto = ActivityUpdateMapper.ToUpdateDto(
            BuildActivity(), new ActivityChanges { RemoveMaxParticipants = true });

        dto.MaxParticipants.Should().BeNull();
    }

    [Test]
    public void ToUpdateDto_WhenSubActivityAdded_KeepsExistingOnesAndAppendsTheNewOne()
    {
        var current = BuildActivity();
        var added = new CreateSubActivityDto
        {
            Name = "Restaurant",
            StartTime = current.EndAt!.Value,
            EndTime = current.EndAt.Value.AddHours(2)
        };

        var dto = ActivityUpdateMapper.ToUpdateDto(
            current, new ActivityChanges { AddedSubActivities = [added] });

        dto.SubActivities.Should().HaveCount(3);
        dto.SubActivities.Select(s => s.Id).Should().Equal("sub-1", "sub-2", null);
        dto.SubActivities[2].Name.Should().Be("Restaurant");
    }

    private static ActivityDetailsDto BuildActivity()
    {
        var start = DateTime.UtcNow.AddDays(1);
        var main = new LocalisationDto { Type = LocalisationType.Address, Address = "Main street 1" };

        return new ActivityDetailsDto
        {
            Id = "activity-1",
            Title = "Bowling",
            Description = "Old",
            StartAt = start,
            EndAt = start.AddHours(3),
            MaxParticipants = 8,
            Localisation = main,
            RequiredEquipments = [new EquipmentDto { Name = "Socks" }],
            SubActivities =
            [
                new SubActivityDetailsDto
                {
                    Id = "sub-1", Name = "Game", StartTime = start, EndTime = start.AddHours(1),
                    Localisation = new LocalisationDto { Type = LocalisationType.Address, Address = "Main street 1" }
                },
                new SubActivityDetailsDto
                {
                    Id = "sub-2", Name = "Dinner", StartTime = start.AddHours(1), EndTime = start.AddHours(2),
                    Localisation = new LocalisationDto { Type = LocalisationType.Address, Address = "Other street 2" }
                }
            ]
        };
    }
}
