using AutoRadar.Api.Domain.Settings;
using AutoRadar.Api.Features.Auth.Common;
using AutoRadar.Api.Infrastructure.Identity;
using FastEndpoints;
using Microsoft.Extensions.Options;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public record LoginRequest(string Email, string Password);

public class LoginEndpoint : Endpoint<LoginRequest, AuthMessageResponse>
{
    private readonly IIdentityService _identityService;
    private readonly AuthSettings _authSettings;

    public LoginEndpoint(IIdentityService identityService, IOptions<AuthSettings> authSettings)
    {
        _identityService = identityService;
        _authSettings = authSettings.Value;
    }

    public override void Configure()
    {
        Post("/api/auth/login");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "User Login";
            s.Description = "Authenticates user and sets HttpOnly JWT access and refresh cookies.";
        });
    }

    public override async Task HandleAsync(LoginRequest req, CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = HttpContext.Request.Headers.UserAgent.ToString();

        var result = await _identityService.LoginAsync(req.Email, req.Password, ipAddress, userAgent);

        if (result.IsFailure)
        {
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        TokenCookieHelper.SetTokenCookies(HttpContext, result.Value.AccessToken, result.Value.RefreshToken, _authSettings);
        Response = new AuthMessageResponse("Logged in successfully.");
    }
}
