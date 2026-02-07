using FluentValidation;
using LmsApi.Application.Interfaces;
using LmsApi.Application.Services;
using LmsApi.Application.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace LmsApi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        return services;
    }
}
