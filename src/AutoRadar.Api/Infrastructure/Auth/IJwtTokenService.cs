namespace AutoRadar.Api.Infrastructure.Auth;

public interface IJwtTokenService
{
    string GenerateToken(string userId, string email, IEnumerable<string> roles);
}
