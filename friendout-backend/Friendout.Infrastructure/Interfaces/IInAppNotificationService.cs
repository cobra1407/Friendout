using System.Collections.Generic;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.Notification;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Query/mutation service for in-app notifications.
/// Consumed by NotificationController to expose endpoints to the frontend.
/// </summary>
public interface IInAppNotificationService
{
    /// <summary>Gets a page of the user's notifications.</summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="skip">The number of notifications to skip.</param>
    /// <param name="take">The maximum number of notifications to return.</param>
    /// <returns>The notifications of the requested page.</returns>
    Task<List<UserNotificationDto>> GetMyNotificationsAsync(string userId, int skip, int take);

    /// <summary>Gets the number of notifications the user has not read yet.</summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The unread count.</returns>
    Task<int> GetUnreadCountAsync(string userId);

    /// <summary>Marks one of the user's notifications as read.</summary>
    /// <param name="id">The notification identifier.</param>
    /// <param name="userId">The user identifier (must own the notification).</param>
    Task MarkAsReadAsync(int id, string userId);

    /// <summary>Marks all the user's notifications as read.</summary>
    /// <param name="userId">The user identifier.</param>
    Task MarkAllAsReadAsync(string userId);

    /// <summary>Deletes one of the user's notifications.</summary>
    /// <param name="id">The notification identifier.</param>
    /// <param name="userId">The user identifier (must own the notification).</param>
    Task DeleteAsync(int id, string userId);
}
