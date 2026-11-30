using System.Security.Claims;
using friendout_backend.RequestModels.McpToken;
using Friendout.Domain.DTOs.McpToken;
using Friendout.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace friendout_backend.Controller;

/// <summary>
/// Management of the current user's MCP access tokens. Web session only: [Authorize] uses the
/// default (JWT) scheme, so an MCP token cannot create or revoke tokens.
/// </summary>
[ApiController]
[Authorize]
[Route("mcp-tokens")]
public class McpTokenController : ControllerBase
{
    private readonly IMcpAccessTokenService _tokenService;

    /// <summary>
    /// Initializes a new instance of the <see cref="McpTokenController"/> class.
    /// </summary>
    /// <param name="tokenService">Service responsible for MCP access tokens.</param>
    public McpTokenController(IMcpAccessTokenService tokenService)
    {
        _tokenService = tokenService;
    }

    /// <summary>
    /// Returns the current user's tokens. The token values are never returned.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<McpAccessTokenDto>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetTokens()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _tokenService.ListAsync(userId);
        return result.IsSuccess ? Ok(result.Data) : BadRequest(new { error = result.ErrorMessage });
    }

    /// <summary>
    /// Creates a token. The response is the only time its value is available.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(CreatedMcpAccessTokenDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CreateToken([FromBody] CreateMcpAccessTokenRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _tokenService.CreateAsync(userId, request.Name, request.Scopes, request.LifetimeDays);
        if (!result.IsSuccess)
            return BadRequest(new { error = result.ErrorMessage });

        // The response contains a secret: no browser or proxy may keep it.
        Response.Headers.CacheControl = "no-store";
        return Ok(result.Data);
    }

    /// <summary>
    /// Revokes one of the current user's tokens.
    /// </summary>
    /// <param name="id">The token ID.</param>
    [HttpDelete("{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> RevokeToken(string id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _tokenService.RevokeAsync(userId, id);
        return result.IsSuccess ? NoContent() : NotFound(new { error = result.ErrorMessage });
    }
}
