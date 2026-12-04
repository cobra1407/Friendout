namespace Friendout.Mcp.Authentication;

public static class McpAuthenticationDefaults
{
    /// <summary>Authentication scheme reading the MCP access token.</summary>
    public const string AuthenticationScheme = "McpAccessToken";

    /// <summary>Authorization policy to apply to the MCP endpoint.</summary>
    public const string Policy = "Mcp";

    /// <summary>Claim type carrying one granted scope (one claim per scope).</summary>
    public const string ScopeClaimType = "mcp_scope";

    // One policy per scope, applied to each tool.
    public const string ReadActivitiesPolicy = "Mcp.ReadActivities";
    public const string CreateActivitiesPolicy = "Mcp.CreateActivities";
    public const string JoinActivitiesPolicy = "Mcp.JoinActivities";
    public const string UpdateActivitiesPolicy = "Mcp.UpdateActivities";
    public const string ReadEquipmentListsPolicy = "Mcp.ReadEquipmentLists";
    public const string WriteEquipmentListsPolicy = "Mcp.WriteEquipmentLists";
}
