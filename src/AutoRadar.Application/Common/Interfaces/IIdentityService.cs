using AutoRadar.Domain.Common.Result;

namespace AutoRadar.Application.Common.Interfaces;

public record LoginTokens(string AccessToken, string RefreshToken);

public interface IIdentityService
{
    Task<Result> RegisterAsync(string email, string password);
    Task<Result<LoginTokens>> LoginAsync(string email, string password, string? ipAddress = null, string? userAgent = null);
    Task<Result<LoginTokens>> RefreshAsync(string refreshToken, string? ipAddress = null, string? userAgent = null);
    Task<Result> LogoutAsync(string refreshToken);
    Task<Result> InitiatePasswordResetAsync(string email);
    Task<Result<string>> VerifyResetCodeAsync(string email, string code);
    Task<Result> ResetPasswordAsync(string email, string resetToken, string newPassword);
    Task<Result> ConfirmEmailAsync(string email, string code);
    Task<Result> ResendConfirmationCodeAsync(string email);
}
