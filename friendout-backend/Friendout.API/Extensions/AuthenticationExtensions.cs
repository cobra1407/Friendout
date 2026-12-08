using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Friendout.Domain.Context;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Interfaces;
using Friendout.Mcp.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace friendout_backend.Extensions;

/// <summary>
/// Authentication setup of the API: JWT bearer tokens, the temporary cookie used during the
/// OAuth sign-in, the Google and Discord providers, and the MCP access tokens.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Registers the authentication schemes of the application.
    /// <list type="bullet">
    /// <item><description>JWT bearer (default scheme): the token is read from the Authorization
    /// header or the <c>auth_token</c> cookie, and is rejected when it has been blacklisted by a
    /// logout or when its user no longer exists.</description></item>
    /// <item><description>A short-lived cookie that holds the OAuth session while the sign-in
    /// completes.</description></item>
    /// <item><description>Google and Discord sign-in. When an access restriction is enabled, the
    /// email (Google) or the guild (Discord) must be on the allow list.</description></item>
    /// <item><description>MCP access tokens, used by the MCP server.</description></item>
    /// </list>
    /// The JWT key is read from the <c>Jwt:Key</c> configuration entry, which is required.
    /// </summary>
    /// <param name="services">The service collection to register the schemes in.</param>
    /// <param name="configuration">Application configuration (JWT, Google and Discord settings).</param>
    /// <returns>The same service collection, to chain calls.</returns>
    public static IServiceCollection AddAppAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSection  = configuration.GetSection("Jwt");
        var jwtKey      = jwtSection["Key"]!;
        var jwtIssuer   = jwtSection.GetValue<string>("Issuer")   ?? "friendout-backend";
        var jwtAudience = jwtSection.GetValue<string>("Audience") ?? "friendout-frontend";

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultSignInScheme       = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options => ConfigureJwtBearer(options, jwtKey, jwtIssuer, jwtAudience))
            .AddCookie(ConfigureCookie)
            .AddGoogle(options  => ConfigureGoogle(options,  configuration))
            .AddDiscord(options => ConfigureDiscord(options, configuration))
            .AddMcpAccessToken();

        return services;
    }

    // -------------------------------------------------------
    // JWT Bearer
    // -------------------------------------------------------

    private static void ConfigureJwtBearer(
        JwtBearerOptions options,
        string jwtKey,
        string jwtIssuer,
        string jwtAudience)
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtIssuer,
            ValidAudience            = jwtAudience,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            RoleClaimType            = ClaimTypes.Role,
            NameClaimType            = JwtRegisteredClaimNames.Name
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                try
                {
                    // Check if this token has been blacklisted (i.e. the user already logged out).
                    // We use the Jti claim (unique token ID) as the blacklist key.
                    var blacklist = context.HttpContext.RequestServices
                        .GetRequiredService<ITokenBlacklistService>();

                    var jti = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
                    if (jti != null && blacklist.IsBlacklisted(jti))
                    {
                        context.Fail("Token has been invalidated.");
                        return;
                    }

                    // Ensures a deleted user is rejected immediately instead of keeping access
                    // until their token naturally expires.
                    var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (userId != null)
                    {
                        var db = context.HttpContext.RequestServices.GetRequiredService<FriendoutDbContext>();
                        var userExists = await db.Users.AnyAsync(u => u.Id == userId);
                        if (!userExists)
                        {
                            context.Fail("User no longer exists.");
                            return;
                        }
                    }
                }
                catch (Exception ex)
                {
                    // The database can be briefly unreachable (outage, restart, network blip).
                    // We can't confirm the token is still valid without it, so we fail the
                    // authentication closed rather than letting the exception bubble up as an
                    // unhandled 500 — that would crash *every* authenticated request (including
                    // the public /api/health endpoint, whenever the caller's browser sends the
                    // auth cookie) instead of degrading gracefully to "unauthenticated".
                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILoggerFactory>()
                        .CreateLogger("Auth");
                    logger.LogError(ex, "Token validation failed: could not reach the database.");
                    context.Fail("Could not validate the token right now.");
                }
            },

            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) &&
                    context.Request.Cookies.TryGetValue("auth_token", out var token))
                {
                    context.Token = token;
                }
                return Task.CompletedTask;
            },

            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode  = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";

                var result = JsonSerializer.Serialize(new
                {
                    error   = "Unauthorized",
                    message = "You must be authenticated to access this resource."
                });

                return context.Response.WriteAsync(result);
            }
        };
    }

    // -------------------------------------------------------
    // Cookie (temporary OAuth session)
    // -------------------------------------------------------

    private static void ConfigureCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = ".AspNetCore.OAuth.Temp";
        options.Cookie.HttpOnly = true;
        // SameAsRequest: Secure flag is derived from the actual request scheme.
        // CookieSecurePolicy.Always would block cookies over HTTP (Docker without TLS).
        // When HTTPS is enabled, Secure=true is applied automatically.
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite     = SameSiteMode.Lax;
    }

    // -------------------------------------------------------
    // Google OAuth
    // -------------------------------------------------------

    private static void ConfigureGoogle(
        Microsoft.AspNetCore.Authentication.Google.GoogleOptions options,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("Authentication:Google");

        options.ClientId     = section["ClientId"]!;
        options.ClientSecret = section["ClientSecret"]!;
        options.CallbackPath = section["CallbackPath"] ?? "/signin-google";
        options.SaveTokens   = true;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.CorrelationCookie.SameSite     = SameSiteMode.Lax;

        // Map the profile picture claim. The `picture` field from Google's userinfo
        // response is a plain string URL, so a simple JSON key mapping is enough.
        options.ClaimActions.MapJsonKey("urn:google:picture", "picture");
        // Whether Google has verified the email (not mapped by default): an unverified one proves nothing about identity.
        options.ClaimActions.MapJsonKey("urn:google:email_verified", "email_verified");

        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.Events.OnRemoteFailure = context =>
        {
            var loginUrl = configuration["Frontend:LoginUrl"] ?? "/login";
            context.HandleResponse();
            context.Response.Redirect($"{loginUrl}?error_code=google_access_denied");
            return Task.CompletedTask;
        };

        options.Events.OnTicketReceived = async context =>
        {
            var loginUrl = configuration["Frontend:LoginUrl"] ?? "/login";
            var email    = context.Principal?.FindFirstValue(ClaimTypes.Email)?.Trim().ToLowerInvariant();

            var settingsService = context.HttpContext.RequestServices.GetRequiredService<ISettingsService>();
            var settings        = await settingsService.GetAccessSettingsAsync();

            // Restriction disabled → open mode, everyone is allowed.
            if (!settings.GoogleRestricted)
            {
                context.Success();
                return;
            }

            // Restriction enabled → email must be in the whitelist.
            var db        = context.HttpContext.RequestServices.GetRequiredService<FriendoutDbContext>();
            var appLog    = context.HttpContext.RequestServices.GetRequiredService<IAppLogService>();
            var allowedEmails = await db.AllowedEmails.Select(e => e.Email).ToListAsync();

            if (string.IsNullOrEmpty(email) || !allowedEmails.Contains(email))
            {
                await appLog.LogWarningAsync("Auth", $"Google login refused — email not in whitelist: {email}");
                var encodedEmail = Uri.EscapeDataString(email ?? "");
                context.Response.Redirect($"{loginUrl}?error_code=google_access_denied&email={encodedEmail}");
                context.HandleResponse();
                return;
            }

            context.Success();
        };
    }

    // -------------------------------------------------------
    // Discord OAuth
    // -------------------------------------------------------

    private static void ConfigureDiscord(
        AspNet.Security.OAuth.Discord.DiscordAuthenticationOptions options,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("Authentication:Discord");

        options.ClientId     = section["ClientId"]!;
        options.ClientSecret = section["ClientSecret"]!;
        options.CallbackPath = section["CallbackPath"] ?? "/signin-discord";
        options.SaveTokens   = true;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

        // The OAuth correlation cookie must follow the actual request scheme.
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.CorrelationCookie.SameSite     = SameSiteMode.Lax;

        // Avatar URL custom claim.
        options.ClaimActions.MapCustomJson("urn:discord:avatar:url", user =>
        {
            if (!user.TryGetProperty("id",     out var idProp)     ||
                !user.TryGetProperty("avatar", out var avatarProp))
                return null;

            var id     = idProp.GetString();
            var avatar = avatarProp.GetString();
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(avatar)) return null;

            var ext = avatar.StartsWith("a_") ? "gif" : "png";
            return $"https://cdn.discordapp.com/avatars/{id}/{avatar}.{ext}?size=512";
        });

        options.Scope.Add("identify");
        options.Scope.Add("email");
        options.Scope.Add("guilds");
        options.ClaimActions.MapJsonKey("urn:discord:guilds", "guilds");
        // Whether Discord has verified the email: an unverified one proves nothing about identity.
        options.ClaimActions.MapJsonKey("urn:discord:verified", "verified");

        options.Events.OnTicketReceived = async context =>
        {
            // Read the login URL from config to generate absolute redirects.
            // A relative redirect (/login) would also work, but an absolute URL
            // is safer behind a reverse proxy.
            var loginUrl    = configuration["Frontend:LoginUrl"] ?? "/login";
            var accessToken = context.Properties?.GetTokenValue("access_token");

            if (string.IsNullOrEmpty(accessToken))
            {
                // error_code: query parameter read by the React frontend (loginpage.tsx)
                context.Response.Redirect($"{loginUrl}?error_code=no_token");
                context.HandleResponse();
                return;
            }

            var httpClientFactory = context.HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>();
            var client = httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await client.GetAsync("https://discord.com/api/users/@me/guilds");
            if (!response.IsSuccessStatusCode)
            {
                context.Response.Redirect($"{loginUrl}?error_code=discord_access_denied");
                context.HandleResponse();
                return;
            }

            var guildsJson = await response.Content.ReadAsStringAsync();
            var guilds     = JsonSerializer.Deserialize<List<DiscordGuild>>(guildsJson) ?? new();

            var settingsService = context.HttpContext.RequestServices.GetRequiredService<ISettingsService>();
            var settings        = await settingsService.GetAccessSettingsAsync();

            // Restriction disabled → skip guild check entirely.
            if (!settings.DiscordRestricted)
            {
                context.Success();
                return;
            }

            var db             = context.HttpContext.RequestServices.GetRequiredService<FriendoutDbContext>();
            var allowedGuildIds = await db.AllowedGuilds.Select(g => g.GuildId).ToListAsync();

            // Restriction enabled: an empty allowlist means no guild is authorized yet,
            // so every login must be refused (not the previous "open" behavior).
            if (!guilds.Any(g => allowedGuildIds.Contains(g.Id)))
            {
                var appLog = context.HttpContext.RequestServices.GetRequiredService<IAppLogService>();

                // Distinguish two very different situations behind the same guild check:
                // - This Discord identity has never had a Friendout account -> normal
                //   "not authorized yet" case, the frontend should show the access-request form.
                // - This Discord identity already has a Friendout account, meaning they used
                //   to be a member of an allowed guild and the admin has since revoked it ->
                //   the access-request form makes no sense here; the frontend should instead
                //   offer the account-deletion flow, since the user can never log back in.
                var discordId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var hadAccountBefore = discordId != null && await db.Accounts.AnyAsync(a =>
                    a.Provider == ProviderEnum.Discord && a.ProviderAccountId == discordId);

                var errorCode = hadAccountBefore ? "discord_guild_access_revoked" : "discord_access_denied";

                await appLog.LogWarningAsync("Auth",
                    hadAccountBefore
                        ? "Login refused — guild access was revoked for an existing account."
                        : "Login refused — no matching allowed guild.");
                context.Response.Redirect($"{loginUrl}?error_code={errorCode}");
                context.HandleResponse();
                return;
            }

            context.Success();
        };

        options.Events.OnRemoteFailure = context =>
        {
            // Read the login URL from config to generate absolute redirects.
            var loginUrl = configuration["Frontend:LoginUrl"] ?? "/login";
            context.HandleResponse();
            context.Response.Redirect($"{loginUrl}?error_code=discord_access_denied");
            return Task.CompletedTask;
        };
    }
}
