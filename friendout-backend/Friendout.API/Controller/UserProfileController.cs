using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using friendout_backend.Helpers;
using friendout_backend.Mappers;
using friendout_backend.RequestModels.User;
using Friendout.Domain.DTOs.User;
using Friendout.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace friendout_backend.Controller;

/// <summary>
/// Controller for managing the authenticated user's own profile
/// (name, email, avatar). Users can only access their own profile.
/// </summary>
[ApiController]
[Authorize]
public class UserProfileController : ControllerBase
{
    private readonly IUserService _userService;

    private readonly IAccountDeletionService _accountDeletionService;
    private readonly ITokenBlacklistService _blacklist;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="userService">Reads and updates the profile of a user.</param>
    /// <param name="accountDeletionService">Handles the deletion of the user's own account.</param>
    /// <param name="blacklist">Invalidates the access token of a user who deletes their account.</param>
    public UserProfileController(
        IUserService userService,
        IAccountDeletionService accountDeletionService,
        ITokenBlacklistService blacklist)
    {
        _userService = userService;
        _accountDeletionService = accountDeletionService;
        _blacklist = blacklist;
    }

    /// <summary>
    /// Returns the authenticated user's profile.
    /// </summary>
    [HttpGet("profile/me")]
    [ProducesResponseType(typeof(UserProfileDto), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetMyProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _userService.GetUserProfileAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.ErrorMessage);

        return Ok(result.Data);
    }

    /// <summary>
    /// Updates the authenticated user's editable profile fields (name only for now).
    /// </summary>
    [HttpPut("profile/me")]
    [ProducesResponseType(typeof(UserProfileDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> UpdateUserProfile([FromBody] UpdateUserProfileDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _userService.UpdateUserProfileAsync(userId, dto);
        if (!result.IsSuccess)
            return BadRequest(result.ErrorMessage);

        return Ok(result.Data);
    }

    /// <summary>
    /// Schedules the deletion of the authenticated user's account and personal data, then ends the session.
    /// </summary>
    /// <param name="deleteCreatedActivities">
    /// If true, activities created by the user are deleted even when others take part in them.
    /// Otherwise those are kept without an owner.
    /// </param>
    [HttpDelete("profile/me")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> DeleteMyAccount([FromQuery] bool deleteCreatedActivities = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _accountDeletionService.ScheduleDeletionAsync(userId, deleteCreatedActivities);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.ErrorMessage });

        // Refresh tokens have been revoked; the current access token must be blacklisted
        // too, otherwise it stays valid until it expires.
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (jti != null)
            _blacklist.Invalidate(jti, DateTime.UtcNow.AddMinutes(15));

        AuthCookies.Delete(HttpContext);

        return Ok(new { scheduledAt = result.Data!.ScheduledAt });
    }

    /// <summary>
    /// Cancels the pending deletion of the authenticated user's account.
    /// </summary>
    [HttpPost("profile/me/deletion/cancel")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CancelMyAccountDeletion()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _accountDeletionService.CancelDeletionAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.ErrorMessage });

        return NoContent();
    }

    /// <summary>
    /// Uploads a custom avatar for the authenticated user.
    /// </summary>
    [HttpPost("profile/me/avatar")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UserProfileDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> UploadAvatar([FromForm] UploadAvatarRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var fileUpload = FileUploadMapper.ToFileUpload(request.Avatar);
        if (fileUpload is null)
            return BadRequest("No file provided.");

        var result = await _userService.UploadAvatarAsync(userId, fileUpload);
        if (!result.IsSuccess)
            return BadRequest(result.ErrorMessage);

        return Ok(result.Data);
    }

    /// <summary>
    /// Resets the authenticated user's avatar back to their original OAuth avatar.
    /// </summary>
    [HttpPost("profile/me/avatar/reset")]
    [ProducesResponseType(typeof(UserProfileDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> ResetAvatar()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _userService.ResetAvatarAsync(userId);
        if (!result.IsSuccess)
            return BadRequest(result.ErrorMessage);

        return Ok(result.Data);
    }
}
