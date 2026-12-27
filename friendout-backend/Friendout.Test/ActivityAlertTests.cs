using FluentAssertions;
using Friendout.Infrastructure.Utils;

namespace Friendout.Test;

public class ActivityAlertTests
{
    private static readonly DateTime Start = new(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc);
    private static readonly ActivityAlert.Place Home = new("1 rue A", "", "", "");
    private static readonly ActivityAlert.Step Meal = new("meal", Start.AddHours(2), Start.AddHours(3), 15, null);

    private static ActivityAlert.Snapshot Snapshot() => new(Start, Start.AddHours(4), 10, Home, [Meal]);

    [Test]
    public void Compare_SameValues_AlertsNobody()
    {
        ActivityAlert.Compare(Snapshot(), Snapshot()).Any.Should().BeFalse();
    }

    [Test]
    public void Compare_SecondsLostByTheForm_AlertsNobody()
    {
        var after = Snapshot() with { Start = Start.AddSeconds(30) };

        ActivityAlert.Compare(Snapshot(), after).Any.Should().BeFalse();
    }

    [Test]
    public void Compare_NewDate_IsReported()
    {
        var after = Snapshot() with { Start = Start.AddDays(1) };

        ActivityAlert.Compare(Snapshot(), after).Date.Should().BeTrue();
    }

    [Test]
    public void Compare_NewPlaceAndPrice_AreReported()
    {
        var after = Snapshot() with { Place = Home with { Address = "2 rue B" }, Price = 12 };

        var changes = ActivityAlert.Compare(Snapshot(), after);

        changes.Place.Should().BeTrue();
        changes.Price.Should().BeTrue();
        changes.Date.Should().BeFalse();
        changes.Describe("fr").Should().Be("Ce qui change : le lieu, le prix.");
    }

    [Test]
    public void Compare_RemovedOrMovedStep_ChangesTheProgramme()
    {
        var removed = Snapshot() with { Steps = [] };
        var moved = Snapshot() with { Steps = [Meal with { Start = Start.AddHours(1) }] };

        ActivityAlert.Compare(Snapshot(), removed).Programme.Should().BeTrue();
        ActivityAlert.Compare(Snapshot(), moved).Programme.Should().BeTrue();
    }
}
