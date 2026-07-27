namespace AutoRadar.Api.Infrastructure.Auth;

public interface IRefreshTokenService
{
    string CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
