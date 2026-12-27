using DigitalQueue.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace DigitalQueue.Configuration;

internal static class JwtAuthentication
{
    public static IServiceCollection AddDigitalQueueJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetRequiredSection(ConfigKeys.Jwt).Get<JwtSettings>()!;
        if (string.IsNullOrWhiteSpace(settings.Issuer) || string.IsNullOrWhiteSpace(settings.Audience))
            throw new InvalidOperationException(Messages.JwtIdentityRequired);
        if (settings.AccessTokenExpirationMinutes <= 0 || settings.ClockSkewSeconds < 0)
            throw new InvalidOperationException(Messages.JwtLifetimeInvalid);

        var encodedKey = settings.Key ?? "";
        var keyBytes = new byte[encodedKey.Length];
        if (!Convert.TryFromBase64String(encodedKey, keyBytes, out var bytesWritten) || bytesWritten < SecurityLimits.MinSigningKeyBytes)
            throw new InvalidOperationException(Messages.JwtSigningKeyInvalid);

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
