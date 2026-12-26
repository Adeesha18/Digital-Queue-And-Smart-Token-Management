using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using DigitalQueue.Configuration;

namespace DigitalQueue.Services;

internal sealed class JwtAccessTokenIssuer(JwtSettings settings, SigningCredentials signing) : IAccessTokenIssuer
{
    public string Issue(User user)
    {
        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            [new("sub", user.UserId.ToString()), new("role", user.Role.ToString())],
            expires: DateTime.UtcNow.AddMinutes(settings.AccessTokenExpirationMinutes),
            signingCredentials: signing);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
