using Friendout.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Friendout.Mcp.Authentication;

/// <summary>
/// Extension methods to plug MCP access token authentication into the ASP.NET Core pipeline.
/// </summary>
public static class McpAuthenticationExtensions
{
    /// <summary>
    /// Registers the MCP token scheme and its policies. The scheme is not the default one:
    /// MCP tokens are only accepted where the <see cref="McpAuthenticationDefaults.Policy"/>
    /// policy is explicitly applied.
    /// </summary>
    /// <param name="builder">The authentication builder.</param>
    /// <returns>The same builder, to chain calls.</returns>
    public static AuthenticationBuilder AddMcpAccessToken(this AuthenticationBuilder builder)
    {
        builder.AddScheme<AuthenticationSchemeOptions, McpAuthenticationHandler>(
            McpAuthenticationDefaults.AuthenticationScheme, _ => { });

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(McpAuthenticationDefaults.Policy, policy => policy
                .AddAuthenticationSchemes(McpAuthenticationDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser());

            AddScopePolicy(options, McpAuthenticationDefaults.ReadActivitiesPolicy, McpTokenScopes.ReadActivities);
            AddScopePolicy(options, McpAuthenticationDefaults.CreateActivitiesPolicy, McpTokenScopes.CreateActivities);
            AddScopePolicy(options, McpAuthenticationDefaults.JoinActivitiesPolicy, McpTokenScopes.JoinActivities);
            AddScopePolicy(options, McpAuthenticationDefaults.UpdateActivitiesPolicy, McpTokenScopes.UpdateActivities);
            AddScopePolicy(options, McpAuthenticationDefaults.ReadEquipmentListsPolicy, McpTokenScopes.ReadEquipmentLists);
            AddScopePolicy(options, McpAuthenticationDefaults.WriteEquipmentListsPolicy, McpTokenScopes.WriteEquipmentLists);
            AddScopePolicy(options, McpAuthenticationDefaults.ReadProposalsPolicy, McpTokenScopes.ReadProposals);
            AddScopePolicy(options, McpAuthenticationDefaults.CreateProposalsPolicy, McpTokenScopes.CreateProposals);
            AddScopePolicy(options, McpAuthenticationDefaults.AnswerProposalsPolicy, McpTokenScopes.AnswerProposals);
        });

        return builder;
    }

    private static void AddScopePolicy(AuthorizationOptions options, string name, McpTokenScopes scope)
        => options.AddPolicy(name, policy => policy
            .RequireClaim(McpAuthenticationDefaults.ScopeClaimType, scope.ToString()));
}
