using Microsoft.OpenApi.Models;

namespace LmsApi.Api.Extensions;

public static class SwaggerServiceExtensions
{
    public static IServiceCollection AddLmsSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "LMS API",
                Version = "v1",
                Description = "Learning Management System API with JWT authentication and role-based authorization. " +
                    "In Development, POST /api/v1/Auth/register accepts an optional **role** (Admin, Instructor, Student) to create users with that role for testing; in Production, role is ignored and new users are Student."
            });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "Bearer",
                In = ParameterLocation.Header,
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\""
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });
        });
        return services;
    }
}
