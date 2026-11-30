namespace Friendout.Mcp.Authentication;

public static class McpAuthenticationDefaults
{
    /// <summary>Authentication scheme reading the MCP access token.</summary>
    public const string AuthenticationScheme = "McpAccessToken";

    /// <summary>Authorization policy to apply to the MCP endpoint.</summary>
    public const string Policy = "Mcp";

    /// <summary>Claim type carrying one granted scope (one claim per scope).</summary>
    public const string ScopeClaimType = "mcp_scope";
}
