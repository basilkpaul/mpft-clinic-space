using ClinicSpace.Application.Auth;
using ClinicSpace.Application.Locations;
using ClinicSpace.Application.Requests;
using ClinicSpace.Application.Requests.Notifications;
using ClinicSpace.Application.Seeding;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSpace.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services.Configure<NotificationOptions>(configuration.GetSection(NotificationOptions.SectionName));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));

        services.AddScoped<AuthService>();
        services.AddScoped<LocationService>();
        services.AddScoped<RequestService>();
        services.AddScoped<DataSeeder>();

        return services;
    }
}
