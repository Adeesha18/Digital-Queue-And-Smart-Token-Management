using DigitalQueue.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace DigitalQueue.Configuration;

internal static class JwtAuthentication
{
    public static IServiceCollection AddDigitalQueueJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetRequiredSection("Jwt").Get<JwtSettings>()!;
        if (string.IsNullOrWhiteSpace(settings.Issuer) || string.IsNullOrWhiteSpace(settings.Audience))
            throw new InvalidOperationException("Set Jwt:Issuer and Jwt:Audience in DigitalQueue/appsettings.json.");
        if (settings.AccessTokenExpirationMinutes <= 0 || settings.ClockSkewSeconds < 0)
            throw new InvalidOperationException("Set Jwt:AccessTokenExpirationMinutes to a positive integer and Jwt:ClockSkewSeconds to a nonnegative integer.");

        var encodedKey = settings.Key ?? "";
        var keyBytes = new byte[encodedKey.Length];
        if (!Convert.TryFromBase64String(encodedKey, keyBytes, out var bytesWritten) || bytesWritten < 32)
            throw new InvalidOperationException("Supply Jwt:Key through a secret store or Jwt__Key. Use at least 32 random bytes encoded as Base64.");

        var key = new SymmetricSecurityKey(keyBytes[..bytesWritten]);
        var signing = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        services.AddSingleton<IAccessTokenIssuer>(new JwtAccessTokenIssuer(settings, signing));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.IncludeErrorDetails = false;
            options.TokenValidationParameters = new()
            {
                ValidIssuer = settings.Issuer,
                ValidAudience = settings.Audience,
                IssuerSigningKey = key,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(settings.ClockSkewSeconds),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            };
        });
        return services;
    }
}
