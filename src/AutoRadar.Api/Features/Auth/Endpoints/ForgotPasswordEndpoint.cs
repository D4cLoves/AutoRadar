using AutoRadar.Application.Common.Interfaces;
using FastEndpoints;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public record ForgotPasswordRequest(string Email);

public class ForgotPasswordEndpoint : Endpoint<ForgotPasswordRequest, AuthMessageResponse>
{
    private readonly IIdentityService _identityService;

    public ForgotPasswordEndpoint(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public override void Configure()
    {
        Post("/api/auth/forgot-password");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Forgot Password";
            s.Description = "Initiates password reset flow and emails a 6-digit code.";
        });
    }

    public override async Task HandleAsync(ForgotPasswordRequest req, CancellationToken ct)
    {
        var result = await _identityService.InitiatePasswordResetAsync(req.Email);

        if (result.IsFailure)
        {
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        Response = new AuthMessageResponse("If the email is registered, a password reset code has been sent.");
    }
}
