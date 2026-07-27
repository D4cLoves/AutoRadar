using AutoRadar.Application.Common.Interfaces;
using FastEndpoints;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public record ResetPasswordRequest(string Email, string ResetToken, string NewPassword);

public class ResetPasswordEndpoint : Endpoint<ResetPasswordRequest, AuthMessageResponse>
{
    private readonly IIdentityService _identityService;

    public ResetPasswordEndpoint(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public override void Configure()
    {
        Post("/api/auth/reset-password");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Reset Password";
            s.Description = "Resets user password using reset token.";
        });
    }

    public override async Task HandleAsync(ResetPasswordRequest req, CancellationToken ct)
    {
        var result = await _identityService.ResetPasswordAsync(req.Email, req.ResetToken, req.NewPassword);

        if (result.IsFailure)
        {
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        Response = new AuthMessageResponse("Password has been reset successfully.");
    }
}
