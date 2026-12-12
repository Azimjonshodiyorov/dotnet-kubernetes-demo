using Demo.Application.Features.Schools;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Demo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<Schools>();
        services.AddScoped<IValidator<CreateSchool>, CreateSchoolValidator>();

        return services;
    }
}
