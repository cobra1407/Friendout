using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Friendout.Mcp.Authentication;

public static class McpAuthenticationExtensions
{
    /// <summary>
    /// Registers the MCP token scheme and its policy. The scheme is not the default one:
    /// MCP tokens are only accepted where the policy is explicitly applied.
    /// </summary>
    public static AuthenticationBuilder AddMcpAccessToken(this AuthenticationBuilder builder)
    {
        builder.AddScheme<AuthenticationSchemeOptions, McpAuthenticationHandler>(
            McpAuthenticationDefaults.AuthenticationScheme, _ => { });

        builder.Services.AddAuthorization(options =>
            options.AddPolicy(McpAuthenticationDefaults.Policy, policy => policy
                .AddAuthenticationSchemes(McpAuthenticationDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()));

        return builder;
    }
}
