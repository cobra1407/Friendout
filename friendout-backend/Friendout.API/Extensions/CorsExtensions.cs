using friendout_backend.Helpers;

namespace friendout_backend.Extensions;

/// <summary>
/// CORS configuration of the API.
/// </summary>
public static class CorsExtensions
{
    /// <summary>
    /// Registers the "AllowFrontend" CORS policy. The allowed origins are read from
    /// Cors:AllowedOrigins (a configuration array or a comma-separated environment value) and
    /// fall back to the local development ports. Credentials are allowed so the
    /// authentication cookies are sent by the frontend.
    /// </summary>
    public static IServiceCollection AddAppCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("AllowFrontend", policy =>
            {
                var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                    ?? EnvLoader.GetCommaSeparated(configuration, "Cors:AllowedOrigins")
                    ?? new[] { "http://localhost:5173", "http://localhost:5122" };

                policy.WithOrigins(origins)
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            });
        });

        return services;
    }
}
