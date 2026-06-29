using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HomeSpaceApi.Data.Entities;
using Microsoft.IdentityModel.Tokens;

namespace HomeSpaceApi.Services;

public sealed class JwtTokenService(IConfiguration configuration)
{
    public string CreateToken(UserEntity user)
    {
        var signingKey = configuration["Jwt:SigningKey"]
            ?? configuration["Auth:TokenSecret"]
            ?? "home-space-development-secret-change-before-production-2026";
        var issuer = configuration["Jwt:Issuer"] ?? "HomeSpaceApi";
        var audience = configuration["Jwt:Audience"] ?? "HomeSpaceMobile";
        var lifetimeMinutes = configuration.GetValue("Jwt:TokenLifetimeMinutes", 10_080);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: DateTime.UtcNow.AddMinutes(lifetimeMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
