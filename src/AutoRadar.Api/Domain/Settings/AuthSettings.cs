namespace AutoRadar.Api.Domain.Settings;

public class AuthSettings
{
    public const string SectionName = "AuthSettings";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "AutoRadar";
    public string Audience { get; set; } = "AutoRadar.Clients";
    public TimeSpan Expires { get; set; } = TimeSpan.FromMinutes(15);
    public TimeSpan RefreshExpires { get; set; } = TimeSpan.FromDays(7);
}
