namespace friendout_backend.Helpers;

/// <summary>
/// Shared handling of the authentication cookies.
/// </summary>
public static class AuthCookies
{
    /// <summary>
    /// Removes the <c>auth_token</c> and <c>refresh_token</c> cookies from the browser.
    /// </summary>
    public static void Delete(HttpContext context)
    {
        var isHttps = context.Request.IsHttps ||
            string.Equals(
                context.Request.Headers["X-Forwarded-Proto"],
                "https",
                StringComparison.OrdinalIgnoreCase);

        context.Response.Cookies.Delete("auth_token", new CookieOptions
        {
            HttpOnly = true,
            Secure = isHttps,
            SameSite = SameSiteMode.Lax
        });

        context.Response.Cookies.Delete("refresh_token", new CookieOptions
        {
            HttpOnly = true,
            Secure = isHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth"
        });
    }
}
