using System.Security.Claims;
using System.Text.Encodings.Web;
using Friendout.Domain.Enums;
using Friendout.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Friendout.Mcp.Authentication;

/// <summary>
/// Authenticates a request from the "Authorization: Bearer mcp_..." header.
/// The user id is exposed as <see cref="ClaimTypes.NameIdentifier"/>, like in the web API.
/// No role claim on purpose: a token never carries administrator rights.
/// </summary>
public class McpAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IMcpAccessTokenService tokenService)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string BearerPrefix = "Bearer ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var identity = await tokenService.ValidateAsync(header[BearerPrefix.Length..].Trim());
        if (identity is null)
            return AuthenticateResult.Fail("Invalid, expired or revoked token.");

        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, identity.UserId) };

        foreach (var scope in Enum.GetValues<McpTokenScopes>())
        {
            if (scope is McpTokenScopes.None or McpTokenScopes.All)
                continue;

            if (identity.Scopes.HasFlag(scope))
                claims.Add(new Claim(McpAuthenticationDefaults.ScopeClaimType, scope.ToString()));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
