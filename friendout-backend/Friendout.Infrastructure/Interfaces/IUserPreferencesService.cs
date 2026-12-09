using System.Threading.Tasks;
using Friendout.Domain.DTOs.Preferences;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Manages a user's own preferences (locale + notification channels).
/// </summary>
public interface IUserPreferencesService
{
    /// <summary>Gets the user's preferences (locale and notification channels).</summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The user's preferences.</returns>
    Task<UserPreferencesDto> GetMyPreferencesAsync(string userId);

    /// <summary>Updates the user's preferences.</summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="dto">The new preferences.</param>
    /// <returns>The updated preferences, or a failure if the values are invalid.</returns>
    Task<ServiceResult<UserPreferencesDto>> UpdateUserPreferencesAsync(string userId, UpdateUserPreferencesDto dto);
}
