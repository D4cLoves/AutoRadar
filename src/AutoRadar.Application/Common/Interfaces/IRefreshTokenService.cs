namespace AutoRadar.Application.Common.Interfaces;

public interface IRefreshTokenService
{
    string CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
