namespace LmsApi.Api.Extensions;

public static class RouteExtensions
{
    public static IEndpointRouteBuilder MapLmsRootRoute(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", () => Results.Json(new
        {
            name = "LMS API",
            description = "Learning Management System API. Use /api/v1/... for versioned endpoints. Routes marked requiresAuth need Authorization: Bearer {token}.",
            swaggerUrl = "/swagger",
            healthUrl = "/health",
            version = "v1",
            routes = new[]
            {
                new { method = "POST", path = "/api/v1/auth/register", description = "Register (returns tokens). Optional: role (Admin/Instructor/Student) in Development only.", requiresAuth = false },
                new { method = "POST", path = "/api/v1/auth/login", description = "Login", requiresAuth = false },
                new { method = "POST", path = "/api/v1/auth/refresh", description = "Refresh tokens", requiresAuth = false },
                new { method = "GET", path = "/api/v1/users", description = "List users", requiresAuth = true },
                new { method = "GET", path = "/api/v1/users/{id}", description = "Get user by ID", requiresAuth = true },
                new { method = "POST", path = "/api/v1/users", description = "Create user", requiresAuth = false },
                new { method = "PUT", path = "/api/v1/users/{id}", description = "Update user", requiresAuth = true },
                new { method = "DELETE", path = "/api/v1/users/{id}", description = "Delete user", requiresAuth = true },
                new { method = "GET", path = "/api/v1/courses", description = "Get all courses", requiresAuth = true },
                new { method = "GET", path = "/api/v1/courses/{id}", description = "Get course by ID", requiresAuth = true },
                new { method = "POST", path = "/api/v1/courses", description = "Create course (Admin only)", requiresAuth = true },
                new { method = "PUT", path = "/api/v1/courses/{id}", description = "Update course", requiresAuth = true },
                new { method = "DELETE", path = "/api/v1/courses/{id}", description = "Delete course (Admin only)", requiresAuth = true },
                new { method = "POST", path = "/api/v1/enrollments", description = "Enroll user in course", requiresAuth = true },
                new { method = "GET", path = "/api/v1/enrollments/user/{userId}", description = "List user enrollments", requiresAuth = true }
            }
        }, options: new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        return app;
    }
}
