using System.Threading.Tasks;
using Friendout.Domain.DTOs.Admin;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Reads and updates the application-wide access settings (which login providers are restricted).
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Gets the current access settings.
    /// </summary>
    /// <returns>Whether Discord and Google logins are restricted to the allow-lists.</returns>
    Task<AccessSettingsDto> GetAccessSettingsAsync();

    /// <summary>
    /// Updates the access settings. A provider cannot be restricted while its allow-list is empty,
    /// otherwise nobody could log in with it anymore.
    /// </summary>
    /// <param name="dto">The new settings.</param>
    /// <returns>The updated settings, or a failure if the change would lock everyone out.</returns>
    Task<ServiceResult<AccessSettingsDto>> UpdateAccessSettingsAsync(UpdateAccessSettingsDto dto);
}
