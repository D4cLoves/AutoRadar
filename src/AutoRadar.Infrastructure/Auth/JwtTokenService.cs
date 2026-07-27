using System.Security.Claims;
using System.Text;
using AutoRadar.Application.Common.Interfaces;
using AutoRadar.Domain.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AutoRadar.Infrastructure.Auth;

public class JwtTokenService : IJwtTokenService
{
    private readonly AuthSettings _authSettings;
    private readonly JsonWebTokenHandler _tokenHandler;

    public JwtTokenService(IOptions<AuthSettings> authOptions)
    {
        _authSettings = authOptions.Value;
        _tokenHandler = new JsonWebTokenHandler();
    }

    public string GenerateToken(string userId, string email, IEnumerable<string> roles)
    {
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = userId,
            [JwtRegisteredClaimNames.Email] = email,
            [ClaimTypes.NameIdentifier] = userId
        };

        var roleList = roles.ToList();
        if (roleList.Any())
        {
            claims[ClaimTypes.Role] = roleList.Count == 1 ? roleList.First() : roleList;
        }

        var secretKeyBytes = Encoding.UTF8.GetBytes(
            string.IsNullOrWhiteSpace(_authSettings.SecretKey) 
                ? "AutoRadar_Super_Secret_Key_For_JWT_Authentication_2026_Minimum_32_Bytes!" 
                : _authSettings.SecretKey);

        var securityKey = new SymmetricSecurityKey(secretKeyBytes);
        var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Claims = claims,
            Expires = DateTime.UtcNow.Add(_authSettings.Expires),
            SigningCredentials = signingCredentials,
            Issuer = _authSettings.Issuer,
            Audience = _authSettings.Audience
        };

        return _tokenHandler.CreateToken(tokenDescriptor);
    }
}
