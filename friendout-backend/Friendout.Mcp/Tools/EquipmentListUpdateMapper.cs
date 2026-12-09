using Friendout.Domain.DTOs.EquipmentList;

namespace Friendout.Mcp.Tools;

/// <summary>Requested changes to an equipment list. A null value means "leave as it is".</summary>
public record EquipmentListChanges
{
    /// <summary>The new name.</summary>
    public string? Name { get; init; }
    /// <summary>The new icon key.</summary>
    public string? Icon { get; init; }
    /// <summary>Items to add to the list.</summary>
    public List<string>? AddItems { get; init; }
    /// <summary>Items to remove from the list.</summary>
    public List<string>? RemoveItems { get; init; }
}

/// <summary>
/// The service update replaces the name, the icon and every item: whatever is missing from the DTO
/// is erased (an omitted icon even falls back to the default one). This turns a partial change
/// into a complete DTO built from the current list, so the AI client never has to resend the
/// whole list and cannot wipe it by forgetting a field.
/// </summary>
public static class EquipmentListUpdateMapper
{
    /// <summary>Builds the complete update DTO by applying the requested changes to the current list.</summary>
    /// <param name="current">The list as it is now.</param>
    /// <param name="changes">The changes requested by the AI client.</param>
    /// <returns>A complete DTO that can be passed to the equipment list service.</returns>
    public static UpdateEquipmentListDto ToUpdateDto(EquipmentListDto current, EquipmentListChanges changes)
    {
        var items = current.Items.ToList();

        if (changes.RemoveItems is { Count: > 0 })
        {
            var toRemove = new HashSet<string>(
                changes.RemoveItems.Select(item => item.Trim()), StringComparer.OrdinalIgnoreCase);
            items.RemoveAll(item => toRemove.Contains(item.Trim()));
        }

        foreach (var added in (changes.AddItems ?? []).Select(item => item.Trim()).Where(item => item.Length > 0))
        {
            // The service also removes duplicates; checking here keeps the order of the existing items.
            if (!items.Contains(added, StringComparer.OrdinalIgnoreCase))
                items.Add(added);
        }

        return new UpdateEquipmentListDto
        {
            Name = string.IsNullOrWhiteSpace(changes.Name) ? current.Name : changes.Name.Trim(),
            Icon = string.IsNullOrWhiteSpace(changes.Icon) ? current.Icon : changes.Icon.Trim(),
            Items = items
        };
    }
}
