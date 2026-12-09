using Friendout.Domain.Context;
using Friendout.Domain.Seeds;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

namespace friendout_backend.Extensions;

/// <summary>
/// Application startup helpers: forwarded headers, database migration and seeding,
/// and static file serving for uploads.
/// </summary>
public static class ApplicationExtensions
{
    /// <summary>
    /// Configures forwarded headers so ASP.NET Core reads X-Forwarded-Proto
    /// correctly when running behind a reverse proxy (Docker / nginx).
    /// Must be registered before AddAuthentication.
    /// </summary>
    public static IServiceCollection AddAppForwardedHeaders(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // Only trust X-Forwarded-* added by our own proxies. With empty lists, any client
            // could forge X-Forwarded-For and get a fresh rate limit bucket on every request.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            // Loopback (local development) and Docker's default address range.
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("127.0.0.0/8"));
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("172.16.0.0/12"));
            options.KnownProxies.Add(System.Net.IPAddress.IPv6Loopback);
            // An external reverse proxy on another machine must be added to KnownProxies.
            // ForwardLimit defaults to 1 hop — too low when there's an external proxy/CDN
            // in front of this container's own nginx (2+ hops). Otherwise every visitor can
            // resolve to the same IP, silently sharing the per-IP rate limiter across everyone.
            options.ForwardLimit = null;
        });

        return services;
    }

    /// <summary>
    /// Applies database migrations and optionally seeds the database.
    /// </summary>
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FriendoutDbContext>();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Seeds the database when Seed:Enabled is true in configuration.
    /// Useful for first-time Docker setup.
    /// </summary>
    public static async Task SeedDatabaseAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Seed:Enabled", false)) return;

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FriendoutDbContext>();
        await DatabaseSeeder.SeedAsync(db);
    }

    /// <summary>
    /// Configures static file serving for uploaded files.
    /// Uploaded files are named with a GUID and never overwritten in place — a new upload
    /// always gets a new filename — so it's safe to cache them aggressively client-side.
    /// This matters when self-hosting on modest hardware (e.g. a Raspberry Pi), since it
    /// avoids re-serving the same image bytes on every page reload.
    /// </summary>
    public static IApplicationBuilder UseAppStaticFiles(
        this IApplicationBuilder app,
        string basePath)
    {
        var uploadsPath = Path.Combine(basePath, "uploads");
        Directory.CreateDirectory(uploadsPath);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPath),
            RequestPath  = "/uploads",
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers["Cache-Control"] = "public, max-age=31536000, immutable";
            }
        });

        return app;
    }
}
