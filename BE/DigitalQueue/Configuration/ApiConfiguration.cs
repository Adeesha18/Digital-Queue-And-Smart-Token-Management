using Microsoft.AspNetCore.DataProtection;
using System.Text.Json.Serialization;

namespace DigitalQueue.Configuration;

internal static class ApiConfiguration
{
    public static WebApplication BuildDigitalQueueApi(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders().AddSimpleConsole();

        var config = builder.Configuration;
        if (builder.Environment.IsDevelopment())
            builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
                policy.WithOrigins("http://localhost:3000").AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
        builder.Services.AddDigitalQueueJwt(config);
        builder.Services.AddSignalR();
        builder.Services.AddScoped<QueueNotifications>();
        builder.Services.AddAuthorization(PermissionService.Configure);
        LoginThrottling.Add(builder.Services, config);
        // JWTs use the configured signing key; this API has no persistent cookies or protected UI state.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddDigitalQueueRepositories(config);
        builder.Services.AddDigitalQueueServices(config);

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
        if (app.Environment.IsDevelopment()) app.UseCors();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHub<QueueHub>("/hubs/queue", options =>
        {
            options.CloseOnAuthenticationExpiration = true;
            options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
        });
        return app;
    }
}
