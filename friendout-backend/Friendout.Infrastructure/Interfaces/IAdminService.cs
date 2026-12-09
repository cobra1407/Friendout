using System.Collections.Generic;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.Admin;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Administration operations: access mode, application logs, allowed Discord guilds and emails,
/// access requests and user management.
/// </summary>
public interface IAdminService
{
    // Access Mode

    /// <summary>
    /// Gets the current access mode, i.e. which login providers are restricted to the allow-lists.
    /// </summary>
    /// <returns>The current access mode.</returns>
    Task<AccessModeDto> GetAccessModeAsync();

    // Logs

    /// <summary>
    /// Gets application log entries, newest first.
    /// </summary>
    /// <param name="level">Optional log level to filter on; <c>null</c> returns every level.</param>
    /// <param name="limit">The maximum number of entries to return.</param>
    /// <param name="skip">The number of entries to skip (pagination).</param>
    /// <returns>The matching log entries.</returns>
    Task<List<AppLogDto>> GetLogsAsync(string? level, int limit, int skip = 0);

    /// <summary>
    /// Deletes every application log entry.
    /// </summary>
    Task ClearLogsAsync();

    // Guilds

    /// <summary>
    /// Gets the Discord guilds whose members are allowed to log in.
    /// </summary>
    /// <returns>The allowed guilds.</returns>
    Task<List<GuildDto>> GetAllowedGuildsAsync();

    /// <summary>
    /// Adds a Discord guild to the allow-list.
    /// </summary>
    /// <param name="dto">The guild to allow.</param>
    /// <returns>The created guild entry, or a failure (e.g. invalid or duplicate guild).</returns>
    Task<ServiceResult<GuildDto>> AddAllowedGuildAsync(AddGuildDto dto);

    /// <summary>
    /// Removes a Discord guild from the allow-list.
    /// </summary>
    /// <param name="id">The identifier of the allow-list entry.</param>
    /// <returns><c>true</c> if the entry was deleted, or a failure if it does not exist.</returns>
    Task<ServiceResult<bool>> DeleteAllowedGuildAsync(int id);

    // Emails

    /// <summary>
    /// Gets the email addresses allowed to log in.
    /// </summary>
    /// <returns>The allowed emails.</returns>
    Task<List<EmailDto>> GetAllowedEmailsAsync();

    /// <summary>
    /// Adds an email address to the allow-list.
    /// </summary>
    /// <param name="dto">The email to allow.</param>
    /// <returns>The created email entry, or a failure (e.g. invalid or duplicate email).</returns>
    Task<ServiceResult<EmailDto>> AddAllowedEmailAsync(AddEmailDto dto);

    /// <summary>
    /// Removes an email address from the allow-list.
    /// </summary>
    /// <param name="id">The identifier of the allow-list entry.</param>
    /// <returns><c>true</c> if the entry was deleted, or a failure if it does not exist.</returns>
    Task<ServiceResult<bool>> DeleteAllowedEmailAsync(int id);

    // Access Requests

    /// <summary>
    /// Gets the access requests submitted by people who are not on the allow-lists.
    /// </summary>
    /// <param name="status">Optional status to filter on; <c>null</c> returns every request.</param>
    /// <returns>The matching access requests.</returns>
    Task<List<AccessRequestDto>> GetAccessRequestsAsync(string? status);

    /// <summary>
    /// Approves or rejects an access request.
    /// </summary>
    /// <param name="id">The access request identifier.</param>
    /// <param name="dto">The resolution to apply.</param>
    /// <returns>The updated access request, or a failure if it cannot be found or resolved.</returns>
    Task<ServiceResult<AccessRequestDto>> ResolveAccessRequestAsync(int id, ResolveAccessRequestDto dto);

    /// <summary>
    /// Submits a new access request (anonymous users can call this).
    /// </summary>
    /// <param name="dto">The email and optional message of the requester.</param>
    /// <returns><c>true</c> if the request was recorded, or a failure (e.g. invalid email).</returns>
    Task<ServiceResult<bool>> SubmitAccessRequestAsync(SubmitAccessRequestDto dto);

    // Users

    /// <summary>
    /// Gets users for the admin panel, paginated.
    /// </summary>
    /// <param name="skip">The number of users to skip.</param>
    /// <param name="take">The maximum number of users to return.</param>
    /// <returns>The users of the requested page.</returns>
    Task<List<UserAdminDto>> GetUsersAsync(int skip = 0, int take = 30);

    /// <summary>
    /// Changes the role of a user.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="dto">The new role.</param>
    /// <returns>The updated user, or a failure if it cannot be found or the change is not allowed.</returns>
    Task<ServiceResult<UserAdminDto>> UpdateUserRoleAsync(string id, UpdateUserRoleDto dto);

    /// <summary>
    /// Deletes a user.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <returns><c>true</c> if the user was deleted, or a failure if it cannot be found or deleted.</returns>
    Task<ServiceResult<bool>> DeleteUserAsync(string id);
}
