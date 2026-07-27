using AutoRadar.Api.Domain.Settings;
using AutoRadar.Api.Features.Auth.Common;
using AutoRadar.Api.Infrastructure.Identity;
using FastEndpoints;
using Microsoft.Extensions.Options;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public class RefreshTokenEndpoint : EndpointWithoutRequest<AuthMessageResponse>
{
    private readonly IIdentityService _identityService;
    private readonly AuthSettings _authSettings;

    public RefreshTokenEndpoint(IIdentityService identityService, IOptions<AuthSettings> authSettings)
    {
        _identityService = identityService;
        _authSettings = authSettings.Value;
    }

    public override void Configure()
    {
        Post("/api/auth/refresh");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Refresh Access Token";
            s.Description = "Rotates refresh token and issues a new access token.";
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var refreshToken = HttpContext.Request.Cookies["autoradar_refresh_token"];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            AddError("The refresh token is missing from the request cookies.");
            ThrowIfAnyErrors();
            return;
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = HttpContext.Request.Headers.UserAgent.ToString();

        var result = await _identityService.RefreshAsync(refreshToken, ipAddress, userAgent);

        if (result.IsFailure)
        {
            TokenCookieHelper.ClearTokenCookies(HttpContext);
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        TokenCookieHelper.SetTokenCookies(HttpContext, result.Value.AccessToken, result.Value.RefreshToken, _authSettings);
        Response = new AuthMessageResponse("Token refreshed successfully.");
    }
}
