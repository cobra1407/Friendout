using FluentAssertions;
using Friendout.Domain.DTOs.Activity;
using Friendout.Domain.DTOs.Equipment;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.DTOs.SubActivity;
using Friendout.Domain.Enums;
using Friendout.Mcp.Tools;

namespace Friendout.Test;

public class ActivityDetailsMapperTests
{
    [Test]
    public void ToMcp_ReturnsEquipmentNamesAndSubActivitiesWithTheirIds()
    {
        var details = BuildDetails();

        var result = ActivityDetailsMapper.ToMcp(details);

        result.Id.Should().Be("activity-1");
        result.RequiredEquipment.Should().Equal("Boots", "Water");
        result.SubActivities.Select(s => s.Id).Should().Equal("sub-1", "sub-2");
        result.SubActivities[1].Location.Should().Be("Chez Marcel");
    }

    [Test]
    public void ToMcp_SortsSubActivitiesByStartTime()
    {
        var details = BuildDetails();
        details.SubActivities.Reverse();

        var result = ActivityDetailsMapper.ToMcp(details);

        result.SubActivities.Select(s => s.Id).Should().Equal("sub-1", "sub-2");
    }

    [Test]
    public void ToMcp_MarksDatesAsUtc()
    {
        var result = ActivityDetailsMapper.ToMcp(BuildDetails());

        result.StartAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        result.EndAtUtc!.Value.Kind.Should().Be(DateTimeKind.Utc);
        result.SubActivities.Should().OnlyContain(s =>
            s.StartAtUtc.Kind == DateTimeKind.Utc && s.EndAtUtc.Kind == DateTimeKind.Utc);
    }

    [Test]
    public void ToMcp_WhenThereIsNoEndOrSubActivity_StillWorks()
    {
        var details = BuildDetails();
        details.EndAt = null;
        details.SubActivities = [];
        details.RequiredEquipments = [];

        var result = ActivityDetailsMapper.ToMcp(details);

        result.EndAtUtc.Should().BeNull();
        result.SubActivities.Should().BeEmpty();
        result.RequiredEquipment.Should().BeEmpty();
    }

    [Test]
    public void McpActivityDetails_DoesNotExposeTheShareLinkOrOtherPeople()
    {
        var propertyNames = typeof(McpActivityDetails).GetProperties().Select(p => p.Name).ToArray();

        propertyNames.Should().NotContain("ShareToken");
        propertyNames.Should().NotContain("Participants");
        propertyNames.Should().NotContain("Comments");
        propertyNames.Should().NotContain("UserEquipments");
    }

    private static ActivityDetailsDto BuildDetails()
    {
        // Unspecified kind, like what the database returns.
        var start = new DateTime(2026, 12, 5, 8, 0, 0, DateTimeKind.Unspecified);

        return new ActivityDetailsDto
        {
            Id = "activity-1",
            Title = "Hike",
            Description = "A walk in the woods",
            StartAt = start,
            EndAt = start.AddHours(6),
            MaxParticipants = 6,
            CreatedBy = "Thomas",
            ShareToken = "secret-share-token",
            Localisation = new LocalisationDto { Type = LocalisationType.Address, DisplayName = "Forest car park" },
            RequiredEquipments =
            [
                new EquipmentDto { EquipmentId = "e1", Name = "Boots" },
                new EquipmentDto { EquipmentId = "e2", Name = "Water" }
            ],
            SubActivities =
            [
                new SubActivityDetailsDto
                {
                    Id = "sub-1", Name = "Walk", StartTime = start, EndTime = start.AddHours(4)
                },
                new SubActivityDetailsDto
                {
                    Id = "sub-2", Name = "Lunch", StartTime = start.AddHours(4), EndTime = start.AddHours(6),
                    Localisation = new LocalisationDto { Type = LocalisationType.Address, DisplayName = "Chez Marcel" }
                }
            ]
        };
    }
}
