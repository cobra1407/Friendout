namespace Friendout.Domain.DTOs.Equipment;

/// <summary>
/// A piece of equipment required for an activity.
/// </summary>
public class EquipmentDto
{
    /// <summary>The equipment identifier.</summary>
    public string EquipmentId { get; set; } = null!;

    /// <summary>The equipment name.</summary>
    public string Name { get; set; } = null!;

    /// <summary>An optional description.</summary>
    public string? Description { get; set; }

    /// <summary>How many of this equipment are needed.</summary>
    public int Quantity { get; set; }
}
