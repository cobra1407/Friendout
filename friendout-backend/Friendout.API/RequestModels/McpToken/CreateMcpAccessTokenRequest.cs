using Friendout.Domain.Enums;

namespace friendout_backend.RequestModels.McpToken;

/// <summary>
/// Body of a token creation. The rules (name, scopes, lifetime) are checked by the service.
/// </summary>
public class CreateMcpAccessTokenRequest
{
    /// <summary>Label to recognise the client, e.g. "Claude Code laptop".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Granted scopes, comma separated, e.g. "ReadActivities, CreateActivities".</summary>
    public McpTokenScopes Scopes { get; set; }

    /// <summary>Lifetime in days. 90 when omitted, 365 at most.</summary>
    public int? LifetimeDays { get; set; }
}
