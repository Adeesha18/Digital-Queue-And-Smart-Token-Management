using Microsoft.AspNetCore.DataProtection;
using System.Text.Json.Serialization;

namespace DigitalQueue.Configuration;

internal static class ApiConfiguration
{
    public static WebApplication BuildDigitalQueueApi(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders().AddSimpleConsole();

        // Runtime and EF tooling use the same private application settings, never user secrets.
        var settings = new ConfigurationBuilder()
            .SetBasePath(builder.Environment.ContentRootPath)
            .AddJsonFile(ConfigKeys.FileName, optional: false, reloadOnChange: false)
            .Build();
        if (builder.Environment.IsDevelopment())
            builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
                policy.WithOrigins(ApiRoutes.DevelopmentOrigin).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
        var config = builder.Configuration;
        builder.Services.AddDigitalQueueJwt(settings);
        builder.Services.AddSignalR();
        builder.Services.AddScoped<QueueNotifications>();
        builder.Services.AddAuthorization(PermissionService.Configure);
        LoginThrottling.Add(builder.Services, config);
        // JWTs use the configured signing key; this API has no persistent cookies or protected UI state.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddDigitalQueueRepositories(settings, config.GetValue(ConfigKeys.Demo, false));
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
            if (context.Request.Path.StartsWithSegments(ApiRoutes.Base))
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers.CacheControl = ApiMetadata.NoStore;
                    return Task.CompletedTask;
                });
            await next(context);
        });
        app.UseExceptionHandler();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options => options.SwaggerEndpoint(ApiRoutes.SwaggerDocument, ApiMetadata.SwaggerTitle));
        }

        app.UseStatusCodePages();
        if (app.Environment.IsDevelopment()) app.UseCors();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHub<QueueHub>(ApiRoutes.QueueHub, options =>
        {
            options.CloseOnAuthenticationExpiration = true;
            options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
        });
        return app;
    }
}
