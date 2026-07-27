using AutoRadar.Application.Common.Interfaces;
using AutoRadar.Api.Features.Auth.Common;
using FastEndpoints;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public class LogoutEndpoint : EndpointWithoutRequest<AuthMessageResponse>
{
    private readonly IIdentityService _identityService;

    public LogoutEndpoint(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public override void Configure()
    {
        Post("/api/auth/logout");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "User Logout";
            s.Description = "Revokes refresh token session and clears HttpOnly cookies.";
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var refreshToken = HttpContext.Request.Cookies["autoradar_refresh_token"];
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await _identityService.LogoutAsync(refreshToken);
        }

        TokenCookieHelper.ClearTokenCookies(HttpContext);
        Response = new AuthMessageResponse("Logged out successfully.");
    }
}
