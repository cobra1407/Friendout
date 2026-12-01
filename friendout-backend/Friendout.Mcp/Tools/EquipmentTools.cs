using System.ComponentModel;
using System.Security.Claims;
using Friendout.Infrastructure.Interfaces;
using Friendout.Mcp.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Friendout.Mcp.Tools;

/// <summary>
/// MCP tools for the user's equipment lists. Read only: the lists are the user's personal data,
/// and the service only returns the ones owned by the token owner.
/// </summary>
[McpServerToolType]
public class EquipmentTools(IEquipmentListService equipmentListService)
{
    [McpServerTool(Name = "list_equipment_lists", ReadOnly = true)]
    [Authorize(Policy = McpAuthenticationDefaults.ReadEquipmentListsPolicy)]
    [Description("Returns the current user's equipment lists (name and items). Use it before creating or updating " +
                 "an activity: if a list fits, copy its items unchanged into requiredEquipment after the user agreed. " +
                 "An empty result means the user has no list: continue without equipment.")]
    public async Task<List<McpEquipmentList>> ListEquipmentLists(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new McpException("User not authenticated.");

        var result = await equipmentListService.GetUserEquipmentListsAsync(userId);
        if (!result.IsSuccess)
            throw new McpException(result.ErrorMessage ?? "Could not read equipment lists.");

        return result.Data!
            .Select(l => new McpEquipmentList(l.Id, l.Name, l.Items))
            .ToList();
    }
}

public record McpEquipmentList(string Id, string Name, List<string> Items);
