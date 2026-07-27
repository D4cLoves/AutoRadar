using AutoRadar.Application.Common.Interfaces;
using FastEndpoints;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public record VerifyResetCodeRequest(string Email, string Code);
public record VerifyResetCodeResponse(string ResetToken);

public class VerifyResetCodeEndpoint : Endpoint<VerifyResetCodeRequest, VerifyResetCodeResponse>
{
    private readonly IIdentityService _identityService;

    public VerifyResetCodeEndpoint(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public override void Configure()
    {
        Post("/api/auth/verify-reset-code");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Verify Password Reset Code";
            s.Description = "Verifies 6-digit code and returns temporary reset token.";
        });
    }

    public override async Task HandleAsync(VerifyResetCodeRequest req, CancellationToken ct)
    {
        var result = await _identityService.VerifyResetCodeAsync(req.Email, req.Code);

        if (result.IsFailure)
        {
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        Response = new VerifyResetCodeResponse(result.Value);
    }
}
