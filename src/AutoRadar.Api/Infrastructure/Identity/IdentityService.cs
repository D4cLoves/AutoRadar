using System.Security.Cryptography;
using System.Text;
using AutoRadar.Api.Common.Result;
using AutoRadar.Api.Domain.Entities;
using AutoRadar.Api.Domain.Errors;
using AutoRadar.Api.Domain.Settings;
using AutoRadar.Api.Infrastructure.Auth;
using AutoRadar.Api.Infrastructure.Persistence;
using AutoRadar.Api.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace AutoRadar.Api.Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IJwtTokenService _jwtService;
    private readonly IRefreshTokenService _refreshService;
    private readonly AppDbContext _dbContext;
    private readonly IDistributedCache _cache;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AuthSettings _authSettings;

    public IdentityService(
        UserManager<AppUser> userManager,
        IJwtTokenService jwtService,
        IRefreshTokenService refreshService,
        AppDbContext dbContext,
        IDistributedCache cache,
        IServiceScopeFactory scopeFactory,
        IOptions<AuthSettings> authSettings)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _refreshService = refreshService;
        _dbContext = dbContext;
        _cache = cache;
        _scopeFactory = scopeFactory;
        _authSettings = authSettings.Value;
    }

    public async Task<Result> RegisterAsync(string email, string password)
    {
        var normalizedEmail = email.ToLowerInvariant();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser != null)
        {
            return Result.Failure(AuthErrors.EmailAlreadyInUse);
        }

        var user = new AppUser { UserName = normalizedEmail, Email = normalizedEmail };
        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            var errors = result.Errors
                .Select(e => Error.Validation("Auth.RegistrationFailed", e.Description))
                .ToList();
            return Result.Failure(errors);
        }

        var codeBytes = new byte[4];
        RandomNumberGenerator.Fill(codeBytes);
        var rawCode = BitConverter.ToUInt32(codeBytes, 0) % 1000000;
        var code = rawCode.ToString("D6");

        var codeKey = $"confirm:code:{normalizedEmail}";
        await _cache.SetStringAsync(codeKey, code, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        });

        var attemptsKey = $"confirm:attempts:{normalizedEmail}";
        await _cache.SetStringAsync(attemptsKey, "0", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        });

        var cooldownKey = $"confirm:cooldown:{normalizedEmail}";
        await _cache.SetStringAsync(cooldownKey, "1", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
        });

        var subject = "Подтверждение регистрации в AutoRadar";
        var body = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e2e8f0; border-radius: 8px;'>
                <h2 style='color: #1a202c;'>Подтверждение регистрации AutoRadar</h2>
                <p style='color: #4a5568;'>Используйте следующий код для подтверждения вашего email-адреса:</p>
                <div style='background-color: #f7fafc; padding: 15px; border-radius: 6px; font-size: 24px; font-weight: bold; letter-spacing: 4px; text-align: center; color: #6366f1; margin: 20px 0;'>
                    {code}
                </div>
                <p style='color: #718096; font-size: 14px;'>Код действителен в течение 5 минут.</p>
            </div>";

        SendEmailInBackground(normalizedEmail, subject, body);

        return Result.Success();
    }

    public async Task<Result<LoginTokens>> LoginAsync(string email, string password, string? ipAddress = null, string? userAgent = null)
    {
        var normalizedEmail = email.ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user == null)
        {
            return AuthErrors.InvalidCredentials;
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Error.Validation("Auth.AccountLocked", "Account is locked due to too many failed attempts. Try again later.");
        }

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            await _userManager.AccessFailedAsync(user);
            if (await _userManager.IsLockedOutAsync(user))
            {
                return Error.Validation("Auth.AccountLocked", "Account is locked due to too many failed attempts. Try again later.");
            }
            return AuthErrors.InvalidCredentials;
        }

        if (!user.EmailConfirmed)
        {
            return AuthErrors.EmailNotConfirmed;
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _jwtService.GenerateToken(user.Id.ToString(), user.Email ?? string.Empty, roles);

        var refreshToken = _refreshService.CreateRefreshToken();
        var refreshHash = _refreshService.HashRefreshToken(refreshToken);

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.Add(_authSettings.RefreshExpires),
            IpAddress = ipAddress,
            UserAgent = userAgent
        });

        await _dbContext.SaveChangesAsync();

        return new LoginTokens(accessToken, refreshToken);
    }

    public async Task<Result<LoginTokens>> RefreshAsync(string refreshToken, string? ipAddress = null, string? userAgent = null)
    {
        var refreshHash = _refreshService.HashRefreshToken(refreshToken);
        var existing = await _dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == refreshHash);

        if (existing == null)
        {
            return AuthErrors.RefreshTokenInvalid;
        }

        if (existing.RevokedAtUtc is not null)
        {
            if (existing.ReplacedByTokenHash != null)
            {
                var activeTokens = await _dbContext.RefreshTokens
                    .Where(t => t.UserId == existing.UserId && t.RevokedAtUtc == null)
                    .ToListAsync();

                foreach (var token in activeTokens)
                {
                    token.RevokedAtUtc = DateTime.UtcNow;
                }

                await _dbContext.SaveChangesAsync();
                return AuthErrors.SessionCompromised;
            }
            
            return AuthErrors.RefreshTokenInvalid;
        }

        if (existing.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return AuthErrors.RefreshTokenExpired;
        }

        var user = await _userManager.FindByIdAsync(existing.UserId.ToString());
        if (user == null)
        {
            return AuthErrors.UserNotFound;
        }

        var roles = await _userManager.GetRolesAsync(user);
        var newAccessToken = _jwtService.GenerateToken(user.Id.ToString(), user.Email ?? string.Empty, roles);

        existing.RevokedAtUtc = DateTime.UtcNow;

        var newRefreshToken = _refreshService.CreateRefreshToken();
        var newRefreshHash = _refreshService.HashRefreshToken(newRefreshToken);
        existing.ReplacedByTokenHash = newRefreshHash;

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = newRefreshHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.Add(_authSettings.RefreshExpires),
            IpAddress = ipAddress ?? existing.IpAddress,
            UserAgent = userAgent ?? existing.UserAgent
        });

        await _dbContext.SaveChangesAsync();

        return new LoginTokens(newAccessToken, newRefreshToken);
    }

    public async Task<Result> LogoutAsync(string refreshToken)
    {
        var refreshHash = _refreshService.HashRefreshToken(refreshToken);

        var existing = await _dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == refreshHash);
        if (existing != null)
        {
            existing.RevokedAtUtc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();
        }

        return Result.Success();
    }

    public async Task<Result> InitiatePasswordResetAsync(string email)
    {
        var normalizedEmail = email.ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        
        var cooldownKey = $"reset:cooldown:{normalizedEmail}";
        var hasCooldown = await _cache.GetStringAsync(cooldownKey);
        if (hasCooldown != null)
        {
            return AuthErrors.ResetCodeRateLimit;
        }

        if (user == null)
        {
            await Task.Delay(50);
            return Result.Success();
        }

        var codeBytes = new byte[4];
        RandomNumberGenerator.Fill(codeBytes);
        var rawCode = BitConverter.ToUInt32(codeBytes, 0) % 1000000;
        var code = rawCode.ToString("D6");

        var codeKey = $"reset:code:{normalizedEmail}";
        await _cache.SetStringAsync(codeKey, code, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(3)
        });

        var attemptsKey = $"reset:attempts:{normalizedEmail}";
        await _cache.SetStringAsync(attemptsKey, "0", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(3)
        });

        await _cache.SetStringAsync(cooldownKey, "1", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
        });

        var subject = "Восстановление пароля AutoRadar";
        var body = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e2e8f0; border-radius: 8px;'>
                <h2 style='color: #1a202c;'>Сброс пароля AutoRadar</h2>
                <p style='color: #4a5568;'>Используйте следующий код подтверждения:</p>
                <div style='background-color: #f7fafc; padding: 15px; border-radius: 6px; font-size: 24px; font-weight: bold; letter-spacing: 4px; text-align: center; color: #6366f1; margin: 20px 0;'>
                    {code}
                </div>
                <p style='color: #718096; font-size: 14px;'>Код действителен в течение 3 минут.</p>
            </div>";

        SendEmailInBackground(normalizedEmail, subject, body);

        return Result.Success();
    }

    public async Task<Result<string>> VerifyResetCodeAsync(string email, string code)
    {
        var normalizedEmail = email.ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user == null)
        {
            return AuthErrors.UserNotFound;
        }

        var attemptsKey = $"reset:attempts:{normalizedEmail}";
        var codeKey = $"reset:code:{normalizedEmail}";

        var attemptsStr = await _cache.GetStringAsync(attemptsKey);
        var attempts = attemptsStr == null ? 0 : int.Parse(attemptsStr);

        if (attempts >= 3)
        {
            await _cache.RemoveAsync(codeKey);
            await _cache.RemoveAsync(attemptsKey);
            return AuthErrors.TooManyResetAttempts;
        }

        var cachedCode = await _cache.GetStringAsync(codeKey);
        if (cachedCode == null || cachedCode != code)
        {
            attempts++;
            await _cache.SetStringAsync(attemptsKey, attempts.ToString(), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(3)
            });

            if (attempts >= 3)
            {
                await _cache.RemoveAsync(codeKey);
                await _cache.RemoveAsync(attemptsKey);
                return AuthErrors.TooManyResetAttempts;
            }

            return AuthErrors.InvalidResetCode;
        }

        var resetToken = Guid.NewGuid().ToString("N");
        var tokenKey = $"reset:token:{normalizedEmail}";

        await _cache.SetStringAsync(tokenKey, resetToken, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });

        await _cache.RemoveAsync(codeKey);
        await _cache.RemoveAsync(attemptsKey);

        return resetToken;
    }

    public async Task<Result> ResetPasswordAsync(string email, string resetToken, string newPassword)
    {
        var normalizedEmail = email.ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user == null)
        {
            return AuthErrors.UserNotFound;
        }

        var tokenKey = $"reset:token:{normalizedEmail}";
        var cachedToken = await _cache.GetStringAsync(tokenKey);
        if (cachedToken == null || cachedToken != resetToken)
        {
            return AuthErrors.InvalidResetToken;
        }

        var removeResult = await _userManager.RemovePasswordAsync(user);
        if (!removeResult.Succeeded)
        {
            var errors = removeResult.Errors
                .Select(e => Error.Validation("Auth.ResetPasswordFailed", e.Description))
                .ToList();
            return Result.Failure(errors);
        }

        var addResult = await _userManager.AddPasswordAsync(user, newPassword);
        if (!addResult.Succeeded)
        {
            var errors = addResult.Errors
                .Select(e => Error.Validation("Auth.ResetPasswordFailed", e.Description))
                .ToList();
            return Result.Failure(errors);
        }

        await _cache.RemoveAsync(tokenKey);

        var activeTokens = await _dbContext.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null)
            .ToListAsync();

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = DateTime.UtcNow;
        }
        await _dbContext.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> ConfirmEmailAsync(string email, string code)
    {
        var normalizedEmail = email.ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user == null)
        {
            return AuthErrors.UserNotFound;
        }

        if (user.EmailConfirmed)
        {
            return Result.Success();
        }

        var attemptsKey = $"confirm:attempts:{normalizedEmail}";
        var codeKey = $"confirm:code:{normalizedEmail}";

        var attemptsStr = await _cache.GetStringAsync(attemptsKey);
        var attempts = attemptsStr == null ? 0 : int.Parse(attemptsStr);

        if (attempts >= 3)
        {
            await _cache.RemoveAsync(codeKey);
            await _cache.RemoveAsync(attemptsKey);
            return AuthErrors.TooManyConfirmationAttempts;
        }

        var cachedCode = await _cache.GetStringAsync(codeKey);
        if (cachedCode == null || cachedCode != code)
        {
            attempts++;
            await _cache.SetStringAsync(attemptsKey, attempts.ToString(), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });

            if (attempts >= 3)
            {
                await _cache.RemoveAsync(codeKey);
                await _cache.RemoveAsync(attemptsKey);
                return AuthErrors.TooManyConfirmationAttempts;
            }

            return AuthErrors.InvalidConfirmationCode;
        }

        user.EmailConfirmed = true;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = updateResult.Errors
                .Select(e => Error.Validation("Auth.ConfirmEmailFailed", e.Description))
                .ToList();
            return Result.Failure(errors);
        }

        await _cache.RemoveAsync(codeKey);
        await _cache.RemoveAsync(attemptsKey);

        return Result.Success();
    }

    public async Task<Result> ResendConfirmationCodeAsync(string email)
    {
        var normalizedEmail = email.ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        
        var cooldownKey = $"confirm:cooldown:{normalizedEmail}";
        var hasCooldown = await _cache.GetStringAsync(cooldownKey);
        if (hasCooldown != null)
        {
            return AuthErrors.ConfirmationCodeRateLimit;
        }

        if (user == null)
        {
            await Task.Delay(50);
            return Result.Success();
        }

        if (user.EmailConfirmed)
        {
            return Result.Success();
        }

        var codeBytes = new byte[4];
        RandomNumberGenerator.Fill(codeBytes);
        var rawCode = BitConverter.ToUInt32(codeBytes, 0) % 1000000;
        var code = rawCode.ToString("D6");

        var codeKey = $"confirm:code:{normalizedEmail}";
        await _cache.SetStringAsync(codeKey, code, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        });

        var attemptsKey = $"confirm:attempts:{normalizedEmail}";
        await _cache.SetStringAsync(attemptsKey, "0", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        });

        await _cache.SetStringAsync(cooldownKey, "1", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
        });

        var subject = "Подтверждение регистрации в AutoRadar";
        var body = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e2e8f0; border-radius: 8px;'>
                <h2 style='color: #1a202c;'>Подтверждение регистрации AutoRadar</h2>
                <p style='color: #4a5568;'>Используйте следующий код для подтверждения вашего email-адреса:</p>
                <div style='background-color: #f7fafc; padding: 15px; border-radius: 6px; font-size: 24px; font-weight: bold; letter-spacing: 4px; text-align: center; color: #6366f1; margin: 20px 0;'>
                    {code}
                </div>
                <p style='color: #718096; font-size: 14px;'>Код действителен в течение 5 минут.</p>
            </div>";

        SendEmailInBackground(normalizedEmail, subject, body);

        return Result.Success();
    }

    private void SendEmailInBackground(string email, string subject, string body)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                await emailSender.SendEmailAsync(email, subject, body);
            }
            catch
            {
                // Silence or log background email error
            }
        });
    }
}
