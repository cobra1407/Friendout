using Friendout.Mcp.Authentication;
using Friendout.Mcp.Tools;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Friendout.Mcp;

/// <summary>
/// Registers and maps the MCP server (the endpoint used by AI clients).
/// </summary>
public static class DependencyInjection
{
    /// <summary>Registers the MCP server and its tools.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same collection, to chain calls.</returns>
    public static IServiceCollection AddFriendoutMcp(this IServiceCollection services)
    {
        services.AddMcpServer()
            .WithHttpTransport()
            .AddAuthorizationFilters()
            .WithTools<ActivityTools>()
            .WithTools<EquipmentTools>()
            .WithTools<ProposalTools>();

        // One instance for the whole app: it holds the per-user write counters.
        services.AddSingleton(_ => new McpWriteThrottle());

        return services;
    }

    /// <summary>Exposes the MCP endpoint, accessible with an MCP access token only.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The same builder, to chain calls.</returns>
    public static IEndpointRouteBuilder MapFriendoutMcp(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMcp("/mcp").RequireAuthorization(McpAuthenticationDefaults.Policy);

        return endpoints;
    }
}
