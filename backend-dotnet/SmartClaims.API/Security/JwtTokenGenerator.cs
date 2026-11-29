using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SmartClaims.Application.DTOs;

namespace SmartClaims.API.Security;

public class JwtTokenGenerator
{
    private readonly IConfiguration _config;

    public JwtTokenGenerator(IConfiguration config)
    {
        _config = config;
    }

    public LoginResponse GenerateToken(string username, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddHours(2);

        // TODO 1: Add two claims to this array:
        // 1) new Claim(ClaimTypes.Name, username)
        // 2) new Claim(ClaimTypes.Role, role)
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role)
        };

        // TODO 2: Pass issuer: _config["Jwt:Issuer"], audience: _config["Jwt:Audience"],
        // claims: claims, expires: expires, signingCredentials: creds
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"], 
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires, 
            signingCredentials: creds
        );

        string jwtString = new JwtSecurityTokenHandler().WriteToken(token);
        return new LoginResponse(jwtString, username, role, expires);
    }
}
