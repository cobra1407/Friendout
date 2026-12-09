namespace Friendout.Domain.DTOs.Equipment;

/// <summary>
/// DTO representing which equipment a user owns for an activity.
/// </summary>
public class UserEquipmentDto
{
    public string EquipmentId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int RequiredQuantity { get; set; }
    public int Quantity { get; set; }
}
