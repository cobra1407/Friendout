using System.ComponentModel;
using System.Security.Claims;
using Friendout.Domain.Constants;
using Friendout.Domain.DTOs.EquipmentList;
using Friendout.Infrastructure.Interfaces;
using Friendout.Mcp.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Friendout.Mcp.Tools;

/// <summary>
/// MCP tools for the user's equipment lists. The service only reads and changes the lists owned by
/// the token owner. There is no delete tool on purpose: deleting is irreversible and the web app
/// already offers it.
/// </summary>
[McpServerToolType]
public class EquipmentTools(IEquipmentListService equipmentListService, McpWriteThrottle writeThrottle)
{
    /// <summary>
    /// The icons the service accepts (<see cref="EquipmentListIcons.AllowedKeys"/>), written out
    /// because an attribute needs a constant. A test keeps the two in sync.
    /// </summary>
    public const string IconKeys =
        "backpack, tent, mountain, bike, footprints, waves, snowflake, utensils, music, camera, dumbbell, gamepad-2, palette, book-open, package";

    [McpServerTool(Name = "list_equipment_lists", ReadOnly = true)]
    [Authorize(Policy = McpAuthenticationDefaults.ReadEquipmentListsPolicy)]
    [Description("Returns the current user's equipment lists (id, name, icon and items). Use it before creating or updating " +
                 "an activity: if a list fits, copy its items unchanged into requiredEquipment after the user agreed. " +
                 "Also use it before create_equipment_list or update_equipment_list, to see what already exists. " +
                 "An empty result means the user has no list: continue without equipment.")]
    public async Task<List<McpEquipmentList>> ListEquipmentLists(ClaimsPrincipal user)
    {
        var result = await equipmentListService.GetUserEquipmentListsAsync(GetUserId(user));
        if (!result.IsSuccess)
            throw new McpException(result.ErrorMessage ?? "Could not read equipment lists.");

        return result.Data!.Select(ToMcp).ToList();
    }

    [McpServerTool(Name = "create_equipment_list", ReadOnly = false, Destructive = false)]
    [Authorize(Policy = McpAuthenticationDefaults.WriteEquipmentListsPolicy)]
    [Description("Creates a reusable equipment list for the current user, to prefill requiredEquipment in later activities. " +
                 "Check list_equipment_lists first: list names are unique, and a similar list may already exist " +
                 "(then use update_equipment_list instead). Confirm the name and items with the user. " +
                 "Only put in the items the user gave or agreed to.")]
    public async Task<McpEquipmentList> CreateEquipmentList(
        ClaimsPrincipal user,
        [Description("Name of the list, 191 characters at most (e.g. \"Hiking\"). Must not match another list of the user.")] string name,
        [Description("Equipment names, 100 at most. Blank entries and duplicates are ignored.")] List<string> items,
        [Description("Icon of the list, one of: " + IconKeys + ". Omit to use the default one.")] string? icon = null)
    {
        var userId = GetUserId(user);
        ValidateIcon(icon);
        writeThrottle.EnsureAllowed(userId);

        var request = new CreateEquipmentListDto
        {
            Name = name,
            Icon = NullIfBlank(icon),
            Items = items ?? []
        };

        var result = await equipmentListService.CreateEquipmentListAsync(userId, request);
        if (!result.IsSuccess)
            throw new McpException(result.ErrorMessage ?? "Could not create the equipment list.");

        return ToMcp(result.Data!);
    }

    [McpServerTool(Name = "update_equipment_list", ReadOnly = false, Destructive = true, Idempotent = true)]
    [Authorize(Policy = McpAuthenticationDefaults.WriteEquipmentListsPolicy)]
    [Description("Changes one of the current user's equipment lists. Only the given fields change: add or remove " +
                 "items without resending the whole list. Activities already created from this list are not affected. " +
                 "Get the id from list_equipment_lists, and confirm the changes with the user first.")]
    public async Task<McpEquipmentList> UpdateEquipmentList(
        ClaimsPrincipal user,
        [Description("List id, as returned by list_equipment_lists.")] string listId,
        [Description("New name. Must not match another list of the user.")] string? name = null,
        [Description("New icon, one of: " + IconKeys + ".")] string? icon = null,
        [Description("Equipment names to add. Items already in the list are ignored.")] List<string>? addItems = null,
        [Description("Equipment names to remove (case does not matter). Items not in the list are ignored.")] List<string>? removeItems = null)
    {
        var userId = GetUserId(user);
        ValidateIcon(icon);

        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(icon) &&
            (addItems is null || addItems.Count == 0) && (removeItems is null || removeItems.Count == 0))
            throw new McpException("Nothing to change: give a name, an icon, addItems or removeItems.");

        writeThrottle.EnsureAllowed(userId);

        var current = await equipmentListService.GetEquipmentListByIdAsync(listId, userId);
        if (!current.IsSuccess)
            throw new McpException(current.ErrorMessage ?? "Equipment list not found.");

        var changes = new EquipmentListChanges
        {
            Name = name,
            Icon = icon,
            AddItems = addItems,
            RemoveItems = removeItems
        };

        var result = await equipmentListService.UpdateEquipmentListAsync(
            listId, userId, EquipmentListUpdateMapper.ToUpdateDto(current.Data!, changes));
        if (!result.IsSuccess)
            throw new McpException(result.ErrorMessage ?? "Could not update the equipment list.");

        return ToMcp(result.Data!);
    }

    private static McpEquipmentList ToMcp(EquipmentListDto list)
        => new(list.Id, list.Name, list.Icon, list.Items);

    /// <summary>
    /// The service silently replaces an unknown icon with the default one. Here an unknown key is
    /// refused instead, so the AI client learns the allowed values and the user gets the icon they asked for.
    /// </summary>
    private static void ValidateIcon(string? icon)
    {
        if (!string.IsNullOrWhiteSpace(icon) && !EquipmentListIcons.IsValid(icon.Trim()))
            throw new McpException($"icon must be one of: {IconKeys}.");
    }

    private static string GetUserId(ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? throw new McpException("User not authenticated.");

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>An equipment list as returned to the AI client.</summary>
/// <param name="Id">The list identifier.</param>
/// <param name="Name">The list name.</param>
/// <param name="Icon">The icon chosen for the list.</param>
/// <param name="Items">The items of the list.</param>
public record McpEquipmentList(string Id, string Name, string Icon, List<string> Items);
