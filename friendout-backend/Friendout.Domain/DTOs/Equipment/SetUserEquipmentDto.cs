namespace Friendout.Domain.DTOs.Equipment;

/// <summary>
/// Request to state how many of an equipment the current user will bring.
/// </summary>
public class SetUserEquipmentDto
{
    /// <summary>The identifier of the equipment.</summary>
    public string EquipmentId { get; set; } = null!;

    /// <summary>The quantity the user brings.</summary>
    public int Quantity { get; set; }
}
