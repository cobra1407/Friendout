using FluentAssertions;
using Friendout.Mcp;
using ModelContextProtocol;

namespace Friendout.Test;

public class McpWriteThrottleTests
{
    [Test]
    public void EnsureAllowed_WhenMinuteQuotaIsUsedUp_Throws()
    {
        using var throttle = new McpWriteThrottle(perMinute: 3, perHour: 100);

        for (var i = 0; i < 3; i++)
            throttle.EnsureAllowed("user-1");

        var act = () => throttle.EnsureAllowed("user-1");

        act.Should().Throw<McpException>();
    }

    [Test]
    public void EnsureAllowed_WhenHourQuotaIsUsedUp_Throws()
    {
        using var throttle = new McpWriteThrottle(perMinute: 100, perHour: 2);

        throttle.EnsureAllowed("user-1");
        throttle.EnsureAllowed("user-1");

        var act = () => throttle.EnsureAllowed("user-1");

        act.Should().Throw<McpException>();
    }

    [Test]
    public void EnsureAllowed_CountsEachUserSeparately()
    {
        using var throttle = new McpWriteThrottle(perMinute: 1, perHour: 10);

        throttle.EnsureAllowed("user-1");

        var otherUser = () => throttle.EnsureAllowed("user-2");

        otherUser.Should().NotThrow();
    }
}
