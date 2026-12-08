using System.Reflection;
using Microsoft.OpenApi;

namespace friendout_backend.Extensions;

/// <summary>
/// Swagger / OpenAPI documentation of the API.
/// </summary>
public static class SwaggerExtensions
{
    /// <summary>
    /// Registers Swagger with a JWT Bearer security scheme. The XML documentation comments of
    /// the assembly are included when the generated file is present, so the summaries written
    /// on controllers and models appear in the Swagger UI.
    /// </summary>
    public static IServiceCollection AddAppSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(opt =>
        {
            opt.SwaggerDoc("v1", new OpenApiInfo { Title = "Friendout API", Version = "v1" });

            opt.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            opt.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
            });

            var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
            if (File.Exists(xmlPath))
                opt.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
        });

        return services;
    }

    /// <summary>
    /// Enables the Swagger JSON endpoint and the Swagger UI.
    /// </summary>
    public static IApplicationBuilder UseAppSwagger(this IApplicationBuilder app)
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        return app;
    }
}
