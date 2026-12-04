using Friendout.Domain.DTOs.EquipmentList;

namespace Friendout.Mcp.Tools;

/// <summary>Requested changes to an equipment list. A null value means "leave as it is".</summary>
public record EquipmentListChanges
{
    public string? Name { get; init; }
    public string? Icon { get; init; }
    public List<string>? AddItems { get; init; }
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
