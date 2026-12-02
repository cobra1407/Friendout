using Friendout.Mcp.Authentication;
using Friendout.Mcp.Tools;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Friendout.Mcp;

public static class DependencyInjection
{
    /// <summary>Registers the MCP server and its tools.</summary>
    public static IServiceCollection AddFriendoutMcp(this IServiceCollection services)
    {
        services.AddMcpServer()
            .WithHttpTransport()
            .AddAuthorizationFilters()
            .WithTools<ActivityTools>()
            .WithTools<EquipmentTools>();

        // One instance for the whole app: it holds the per-user write counters.
        services.AddSingleton(_ => new McpWriteThrottle());

        return services;
    }

    /// <summary>Exposes the MCP endpoint, accessible with an MCP access token only.</summary>
    public static IEndpointRouteBuilder MapFriendoutMcp(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMcp("/mcp").RequireAuthorization(McpAuthenticationDefaults.Policy);

        return endpoints;
    }
}
