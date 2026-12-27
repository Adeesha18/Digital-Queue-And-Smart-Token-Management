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
            [new(ApiMetadata.SubjectClaim, user.UserId.ToString()), new(ApiMetadata.RoleClaim, user.Role.ToString())],
            expires: DateTime.UtcNow.AddMinutes(settings.AccessTokenExpirationMinutes),
            signingCredentials: signing);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
