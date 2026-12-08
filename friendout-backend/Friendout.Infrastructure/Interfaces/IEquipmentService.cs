using System.Collections.Generic;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.Equipment;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Interface of the service that manages the equipment of users.
/// </summary>
public interface IEquipmentService
{
    /// <summary>
    /// Gets the equipment a user owns for a given activity.
    /// </summary>
    /// <param name="activityId">ID of the activity</param>
    /// <param name="userId">ID of the user</param>
    /// <returns>The list of equipment with the quantity owned by the user</returns>
    Task<ServiceResult<List<UserEquipmentDto>>> GetUserEquipmentForActivityAsync(string activityId, string userId);

    /// <summary>
    /// Sets the quantity of an equipment item owned by a user.
    /// When the quantity is greater than 0, the equipment is added or updated.
    /// When the quantity is 0 or less, the equipment is removed.
    /// </summary>
    /// <param name="activityId">Identifier of the activity</param>
    /// <param name="equipmentId">Identifier of the equipment</param>
    /// <param name="userId">Identifier of the user</param>
    /// <param name="quantity">
    /// Quantity owned by the user.
    /// A value &lt;= 0 removes the equipment.
    /// </param>
    /// <returns>
    /// A <see cref="ServiceResult{T}"/> indicating whether the operation succeeded.
    /// </returns>
    Task<ServiceResult<List<UserEquipmentDto>>> SetUserEquipmentAsync(string activityId, string equipmentId, string userId, int quantity);
    
    /// <summary>
    /// Checks whether the user owns a specific equipment item.
    /// </summary>
    /// <param name="equipmentId">ID of the equipment</param>
    /// <param name="userId">ID of the user</param>
    /// <returns>True when the user owns the equipment, false otherwise</returns>
    Task<ServiceResult<bool>> UserHasEquipmentAsync(string equipmentId, string userId);
}
