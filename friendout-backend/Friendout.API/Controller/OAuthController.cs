using AspNet.Security.OAuth.Discord;
using Friendout.Infrastructure.Utils;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace friendout_backend.Controller;

/// <summary>
/// Handles OAuth2 authentication.
/// </summary>
[ApiController]
[Route("auth")]
[EnableRateLimiting("auth")]
public class OAuthController : ControllerBase
{
    /// <summary>
    /// Key under which the validated return path travels in <see cref="AuthenticationProperties.Items"/>.
    /// The items are stored in the protected OAuth <c>state</c>, so they cannot be altered by the
    /// client while the user is at the provider.
    /// </summary>
    internal const string ReturnPathItemKey = "returnPath";

    /// <summary>
    /// Initiates the OAuth2 login flow with Discord.
    /// </summary>
    /// <param name="returnPath">Optional in-app path to open after login (e.g. <c>/share/abc</c>); ignored unless it passes <see cref="UrlSafety.IsSafeReturnPath"/>.</param>
    [HttpGet("discord")]
    public IActionResult LoginWithDiscord([FromQuery] string? returnPath = null)
    {
        var properties = CreateProperties("/api/oauth/callback/discord", returnPath);
        return Challenge(properties, DiscordAuthenticationDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Initiates the OAuth2 login flow with Google.
    /// </summary>
    /// <param name="returnPath">Optional in-app path to open after login (e.g. <c>/share/abc</c>); ignored unless it passes <see cref="UrlSafety.IsSafeReturnPath"/>.</param>
    [HttpGet("google")]
    public IActionResult LoginWithGoogle([FromQuery] string? returnPath = null)
    {
        var properties = CreateProperties("/api/oauth/callback/google", returnPath);
        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    private static AuthenticationProperties CreateProperties(string callbackPath, string? returnPath)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = callbackPath,
            IsPersistent = true
        };

        if (UrlSafety.IsSafeReturnPath(returnPath))
            properties.Items[ReturnPathItemKey] = returnPath;

        return properties;
    }
}
