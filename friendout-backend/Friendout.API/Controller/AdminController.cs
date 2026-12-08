using System.Text;
using Friendout.Domain.DTOs.Admin;
using Friendout.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace friendout_backend.Controller;

/// <summary>
/// Administration endpoints — restricted to users with the Admin role.
/// Manages allowed guilds, allowed emails, access requests, and user roles.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ISettingsService _settingsService;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="adminService">Administration operations (logs, allow lists, access requests, users).</param>
    /// <param name="settingsService">Application settings, used for the access restriction toggles.</param>
    public AdminController(IAdminService adminService, ISettingsService settingsService)
    {
        _adminService = adminService;
        _settingsService = settingsService;
    }

    private IActionResult MapError(string errorMessage) => errorMessage switch
    {
        "not_found" => NotFound(),
        "guild_already_exists" => Conflict(new { error = errorMessage }),
        "email_already_exists" => Conflict(new { error = errorMessage }),
        "request_already_resolved" => BadRequest(new { error = errorMessage }),
        "last_admin" => BadRequest(new { error = errorMessage }),
        "cannot_delete_self" => BadRequest(new { error = errorMessage }),
        "no_login_method_left" => BadRequest(new { error = errorMessage }),
        _ => StatusCode(500, new { error = errorMessage })
    };

    // -------------------------
    // Access Mode
    // -------------------------

    /// <summary>Returns the current access mode of the application.</summary>
    [HttpGet("admin/access-mode")]
    public async Task<IActionResult> GetAccessMode()
        => Ok(await _adminService.GetAccessModeAsync());

    // -------------------------
    // Access Settings
    // -------------------------

    /// <summary>Returns the current Discord and Google restriction toggles.</summary>
    [HttpGet("admin/access-settings")]
    public async Task<IActionResult> GetAccessSettings()
        => Ok(await _settingsService.GetAccessSettingsAsync());

    /// <summary>Updates the Discord and Google restriction toggles.</summary>
    [HttpPut("admin/access-settings")]
    public async Task<IActionResult> UpdateAccessSettings([FromBody] UpdateAccessSettingsDto dto)
    {
        var result = await _settingsService.UpdateAccessSettingsAsync(dto);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return Ok(result.Data);
    }

    // -------------------------
    // Logs
    // -------------------------

    /// <summary>
    /// Returns application logs, optionally filtered by level, with paging.
    /// <paramref name="limit"/> is clamped between 1 and 1000.
    /// </summary>
    /// <param name="level">Log level to keep. All levels when omitted.</param>
    /// <param name="limit">Maximum number of logs to return.</param>
    /// <param name="skip">Number of logs to skip.</param>
    [HttpGet("admin/logs")]
    public async Task<IActionResult> GetLogs([FromQuery] string? level = null, [FromQuery] int limit = 50,
        [FromQuery] int skip = 0)
        => Ok(await _adminService.GetLogsAsync(level, Math.Clamp(limit, 1, 1000), skip));

    /// <summary>Deletes all the application logs.</summary>
    [HttpDelete("admin/logs")]
    public async Task<IActionResult> ClearLogs()
    {
        await _adminService.ClearLogsAsync();
        return NoContent();
    }

    /// <summary>Downloads up to 10,000 application logs as a CSV file.</summary>
    [HttpGet("admin/logs/export")]
    public async Task<IActionResult> ExportLogs()
    {
        var logs = await _adminService.GetLogsAsync(null, 10000);

        var csv = new StringBuilder();
        csv.AppendLine("Id,Level,Category,Message,Exception,CreatedAt");
        foreach (var log in logs)
        {
            csv.AppendLine(
                $"{log.Id},{log.Level},{Escape(log.Category)},{Escape(log.Message)}," +
                $"{Escape(log.Exception ?? "")},{log.CreatedAt:O}"
            );
        }

        var filename = $"friendout-logs-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", filename);
    }

    private static string Escape(string value)
        => $"\"{value.Replace("\"", "\"\"")}\"";

    // -------------------------
    // Guilds
    // -------------------------

    /// <summary>Lists the Discord guilds whose members are allowed to sign in.</summary>
    [HttpGet("admin/allowed-guilds")]
    public async Task<IActionResult> GetAllowedGuilds()
        => Ok(await _adminService.GetAllowedGuildsAsync());

    /// <summary>Adds a Discord guild to the allowed list. Returns 409 when it is already there.</summary>
    [HttpPost("admin/allowed-guilds")]
    public async Task<IActionResult> AddAllowedGuild([FromBody] AddGuildDto dto)
    {
        var result = await _adminService.AddAllowedGuildAsync(dto);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return Created(string.Empty, result.Data);
    }

    /// <summary>Removes a Discord guild from the allowed list. Returns 404 when it does not exist.</summary>
    [HttpDelete("admin/allowed-guilds/{id:int}")]
    public async Task<IActionResult> DeleteAllowedGuild(int id)
    {
        var result = await _adminService.DeleteAllowedGuildAsync(id);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return NoContent();
    }

    // -------------------------
    // Emails
    // -------------------------

    /// <summary>Lists the email addresses that are allowed to sign in.</summary>
    [HttpGet("admin/allowed-emails")]
    public async Task<IActionResult> GetAllowedEmails()
        => Ok(await _adminService.GetAllowedEmailsAsync());

    /// <summary>Adds an email address to the allowed list. Returns 409 when it is already there.</summary>
    [HttpPost("admin/allowed-emails")]
    public async Task<IActionResult> AddAllowedEmail([FromBody] AddEmailDto dto)
    {
        var result = await _adminService.AddAllowedEmailAsync(dto);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return Created(string.Empty, result.Data);
    }

    /// <summary>Removes an email address from the allowed list. Returns 404 when it does not exist.</summary>
    [HttpDelete("admin/allowed-emails/{id:int}")]
    public async Task<IActionResult> DeleteAllowedEmail(int id)
    {
        var result = await _adminService.DeleteAllowedEmailAsync(id);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return NoContent();
    }

    // -------------------------
    // Access Requests
    // -------------------------

    /// <summary>Lists the access requests, optionally filtered by status.</summary>
    /// <param name="status">Status to keep. All requests when omitted.</param>
    [HttpGet("admin/access-requests")]
    public async Task<IActionResult> GetAccessRequests([FromQuery] string? status = null)
        => Ok(await _adminService.GetAccessRequestsAsync(status));

    /// <summary>
    /// Resolves an access request with the decision given in the body. Returns 404 when the
    /// request does not exist and 400 when it was already resolved.
    /// </summary>
    [HttpPut("admin/access-requests/{id:int}")]
    public async Task<IActionResult> ResolveAccessRequest(int id, [FromBody] ResolveAccessRequestDto dto)
    {
        var result = await _adminService.ResolveAccessRequestAsync(id, dto);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return Ok(result.Data);
    }

    // -------------------------
    // Users
    // -------------------------

    /// <summary>
    /// Lists the users with paging. <paramref name="take"/> is clamped between 1 and 100.
    /// </summary>
    /// <param name="skip">Number of users to skip.</param>
    /// <param name="take">Maximum number of users to return.</param>
    [HttpGet("admin/users")]
    public async Task<IActionResult> GetUsers([FromQuery] int skip = 0, [FromQuery] int take = 30)
        => Ok(await _adminService.GetUsersAsync(skip, Math.Clamp(take, 1, 100)));

    /// <summary>
    /// Changes the role of a user. Refused (400) when it would leave the application without
    /// an administrator.
    /// </summary>
    [HttpPut("admin/users/{id}/role")]
    public async Task<IActionResult> UpdateUserRole(string id, [FromBody] UpdateUserRoleDto dto)
    {
        var result = await _adminService.UpdateUserRoleAsync(id, dto);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return Ok(result.Data);
    }

    /// <summary>
    /// Deletes a user account. Refused (400) when the administrator targets their own account
    /// or when it is the last administrator.
    /// </summary>
    [HttpDelete("admin/users/{id}")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var result = await _adminService.DeleteUserAsync(id);
        if (!result.IsSuccess) return MapError(result.ErrorMessage);
        return NoContent();
    }
}
