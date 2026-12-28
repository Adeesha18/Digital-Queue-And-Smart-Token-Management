using Microsoft.AspNetCore.Identity;

namespace DigitalQueue.Configuration;

internal static class ServiceRegistration
{
    public static void AddDigitalQueueServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeZoneInfo.FindSystemTimeZoneById(configuration[ConfigKeys.TimeZone]!));
        services.AddHttpContextAccessor();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IServiceQueryService, ServiceQueryService>();
        services.AddScoped<RequestScope>();
        services.AddScoped<ServiceCalendar>();
        services.AddScoped<SettingsStore>();
        services.AddScoped<TicketTracker>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IServiceManagementService, ServiceManagementService>();
        services.AddScoped<ICounterService, CounterService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IQueueService, QueueService>();
        services.AddScoped<IReportService, ReportService>();
    }
}
