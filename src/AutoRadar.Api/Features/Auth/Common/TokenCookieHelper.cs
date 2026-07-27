using AutoRadar.Api.Domain.Settings;

namespace AutoRadar.Api.Features.Auth.Common;

public static class TokenCookieHelper
{
    public static void SetTokenCookies(HttpContext context, string accessToken, string refreshToken, AuthSettings settings)
    {
        var accessOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.UtcNow.Add(settings.Expires)
        };

        var refreshOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.UtcNow.Add(settings.RefreshExpires)
        };

        context.Response.Cookies.Append("autoradar_access_token", accessToken, accessOptions);
        context.Response.Cookies.Append("autoradar_refresh_token", refreshToken, refreshOptions);
    }

    public static void ClearTokenCookies(HttpContext context)
    {
        context.Response.Cookies.Delete("autoradar_access_token");
        context.Response.Cookies.Delete("autoradar_refresh_token");
    }
}
