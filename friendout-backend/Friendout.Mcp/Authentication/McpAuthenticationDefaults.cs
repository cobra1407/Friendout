namespace Friendout.Mcp.Authentication;

/// <summary>
/// Names shared by the MCP authentication scheme, its claims and its authorization policies.
/// </summary>
public static class McpAuthenticationDefaults
{
    /// <summary>Authentication scheme reading the MCP access token.</summary>
    public const string AuthenticationScheme = "McpAccessToken";

    /// <summary>Authorization policy to apply to the MCP endpoint.</summary>
    public const string Policy = "Mcp";

    /// <summary>Claim type carrying one granted scope (one claim per scope).</summary>
    public const string ScopeClaimType = "mcp_scope";

    // One policy per scope, applied to each tool.

    /// <summary>Policy requiring the scope to read activities.</summary>
    public const string ReadActivitiesPolicy = "Mcp.ReadActivities";
    /// <summary>Policy requiring the scope to create activities.</summary>
    public const string CreateActivitiesPolicy = "Mcp.CreateActivities";
    /// <summary>Policy requiring the scope to join activities.</summary>
    public const string JoinActivitiesPolicy = "Mcp.JoinActivities";
    /// <summary>Policy requiring the scope to update activities.</summary>
    public const string UpdateActivitiesPolicy = "Mcp.UpdateActivities";
    /// <summary>Policy requiring the scope to read equipment lists.</summary>
    public const string ReadEquipmentListsPolicy = "Mcp.ReadEquipmentLists";
    /// <summary>Policy requiring the scope to create or change equipment lists.</summary>
    public const string WriteEquipmentListsPolicy = "Mcp.WriteEquipmentLists";
    /// <summary>Policy requiring the scope to read proposals (and the best dates of one's own proposals).</summary>
    public const string ReadProposalsPolicy = "Mcp.ReadProposals";
    /// <summary>Policy requiring the scope to create proposals.</summary>
    public const string CreateProposalsPolicy = "Mcp.CreateProposals";
    /// <summary>Policy requiring the scope to answer proposals (interest and availabilities).</summary>
    public const string AnswerProposalsPolicy = "Mcp.AnswerProposals";
}
