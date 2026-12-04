using FluentAssertions;
using Friendout.Domain.Constants;
using Friendout.Domain.Enums;
using Friendout.Mcp.Tools;

namespace Friendout.Test;

public class EquipmentToolsTests
{
    [Test]
    public void IconKeys_ListsExactlyTheIconsTheBackendAccepts()
    {
        var documented = EquipmentTools.IconKeys.Split(", ");

        documented.Should().BeEquivalentTo(EquipmentListIcons.AllowedKeys);
    }

    [Test]
    public void AllScopes_IncludesEveryDefinedScope()
    {
        var scopes = Enum.GetValues<McpTokenScopes>()
            .Where(scope => scope is not (McpTokenScopes.None or McpTokenScopes.All));

        foreach (var scope in scopes)
            McpTokenScopes.All.HasFlag(scope).Should().BeTrue($"{scope} must be part of All");
    }

    [Test]
    public void WriteEquipmentLists_IsNotGrantedByTheOlderScopes()
    {
        // A token created before this scope existed had all five older scopes and must not gain it.
        var oldAll = McpTokenScopes.ReadActivities | McpTokenScopes.CreateActivities |
                     McpTokenScopes.JoinActivities | McpTokenScopes.UpdateActivities |
                     McpTokenScopes.ReadEquipmentLists;

        oldAll.HasFlag(McpTokenScopes.WriteEquipmentLists).Should().BeFalse();
    }
}
