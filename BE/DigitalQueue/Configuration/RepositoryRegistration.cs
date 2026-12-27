using DigitalQueue.Data;
using DigitalQueue.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DigitalQueue.Configuration;

internal static class RepositoryRegistration
{
    public static void AddDigitalQueueRepositories(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("DigitalQueue");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Supply ConnectionStrings:DigitalQueue in appsettings.json.");

        var demo = configuration.GetValue("SeedDemo", false);
        services.AddDbContext<DigitalQueueDbContext>((provider, options) => options
            .UseSqlServer(connection)
            .UseSeeding((context, _) => StarterDataSeeder.Seed((DigitalQueueDbContext)context, demo))
            .UseAsyncSeeding((context, _, cancellationToken) => StarterDataSeeder.SeedAsync((DigitalQueueDbContext)context, demo, cancellationToken))
            .AddInterceptors(provider.GetServices<IInterceptor>()));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<ICounterRepository, CounterRepository>();
        services.AddScoped<ITokenRepository, TokenRepository>();
        services.AddScoped<IQueueRepository, QueueRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
    }
}
