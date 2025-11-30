using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Infrastructure.Configurations;

namespace Pharma.Identity.Infrastructure.Services;

public class JwtTokenService(IJwtTokenConfiguration jwtTokenConfiguration) : IJwtTokenService
{
    public string GenerateAccessToken(Ulid userId, string email)
    {
        var secretKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtTokenConfiguration.SecretKey));
        
        var signingCredentials = new SigningCredentials(secretKey, SecurityAlgorithms.HmacSha512);
        
        var claims = new[]
        {
            new Claim("userId", userId.ToString()),
            new Claim(ClaimTypes.Email, email)
        };
        
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(jwtTokenConfiguration.AccessTokenExpirationMinutes),
            Issuer = jwtTokenConfiguration.Issuer,
            Audience = jwtTokenConfiguration.Audience,
            SigningCredentials = signingCredentials
        };
        
        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        
        return tokenHandler.WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var tokenData = new byte[32];
        RandomNumberGenerator.Fill(tokenData);
        return Convert.ToBase64String(tokenData);
    }

}