using DigitalQueue.Data;
using DigitalQueue.Data.Repositories;
using DigitalQueue.Configuration;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var sources = builder.Configuration.Sources;
var baseSettingsIndex = sources.ToList().FindIndex(source => source is JsonConfigurationSource { Path: "appsettings.json" });
if (builder.Environment.IsDevelopment() && baseSettingsIndex >= 0)
    sources.Insert(baseSettingsIndex + 1, new JsonConfigurationSource { Path = "appsettings.local.json", Optional = true });
var config = builder.Configuration;
var app = Program.BuildApplication(builder);
if (args.Contains("--provision-admin"))
{
    using var scope = app.Services.CreateScope();
    var admin = config.GetSection("Admin").Get<AdminSettings>() ?? new AdminSettings();
    if (!Validator.TryValidateObject(admin, new ValidationContext(admin), null, true))
    {
        Console.Error.WriteLine("Supply Admin:Name (up to 150 characters), a valid Admin:Email, and Admin:Password (10-128 characters) through configuration.");
        Environment.ExitCode = 1;
        return;
    }
    var request = new RegisterRequest(admin.Name, admin.Email, admin.Password);
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<DigitalQueueDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await scope.ServiceProvider.GetRequiredService<IAuthService>().Create(request, UserRole.Admin, default);
        await tx.CommitAsync();
        Console.WriteLine("Administrator created.");
    }
    catch (RequestFailure failure) { Console.Error.WriteLine(failure.Message); Environment.ExitCode = 1; }
    catch (Exception ex) when (ex.GetBaseException() is SqlException)
    {
        Console.Error.WriteLine("Provisioning failed. Check SQL Server access, migrations and account uniqueness.");
        Environment.ExitCode = 1;
    }
    return;
}
await HospitalSeeder.SeedAsync(app);
await app.RunAsync();

partial class Program
{
    internal static WebApplication BuildApplication(WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders().AddSimpleConsole();
        var config = builder.Configuration;
        var connection = config.GetConnectionString("DigitalQueue");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Supply ConnectionStrings:DigitalQueue through local settings, user secrets, or ConnectionStrings__DigitalQueue.");
        builder.Services.AddDigitalQueueJwt(config);
        builder.Services.AddAuthorization(PermissionService.Configure);
        LoginThrottling.Add(builder.Services, config);
        // JWTs use the configured signing key; this API has no persistent cookies or protected UI state.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddDbContext<DigitalQueueDbContext>((services, options) => options
            .UseSqlServer(connection)
            .AddInterceptors(services.GetServices<IInterceptor>()));
        builder.Services.AddSingleton(TimeZoneInfo.FindSystemTimeZoneById(config["FacilityTimeZone"]!));
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<RequestScope>();
        builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<IServiceRepository, ServiceRepository>();
        builder.Services.AddScoped<ICounterRepository, CounterRepository>();
        builder.Services.AddScoped<ITokenRepository, TokenRepository>();
        builder.Services.AddScoped<IQueueRepository, QueueRepository>();
        builder.Services.AddScoped<IReportRepository, ReportRepository>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<IServiceManagementService, ServiceManagementService>();
        builder.Services.AddScoped<ICounterService, CounterService>();
        builder.Services.AddScoped<ITokenService, TokenService>();
        builder.Services.AddScoped<IQueueService, QueueService>();
        builder.Services.AddScoped<IReportService, ReportService>();

        builder.Services.AddControllers(o => o.Filters.Add<RequestTransaction>()).AddJsonOptions(o =>
        {
            o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        });
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<DigitalQueue.Infrastructure.Errors.GlobalExceptionHandler>();
        if (builder.Environment.IsDevelopment())
            builder.Services.AddDigitalQueueSwagger();

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return Task.CompletedTask;
                });
            await next(context);
        });
        app.UseExceptionHandler();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("v1/swagger.json", "Digital Queue API v1"));
        }

        app.UseStatusCodePages();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        return app;
    }
}
