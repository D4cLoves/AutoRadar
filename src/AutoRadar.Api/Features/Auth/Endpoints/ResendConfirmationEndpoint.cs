using AutoRadar.Application.Common.Interfaces;
using FastEndpoints;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public record ResendConfirmationRequest(string Email);

public class ResendConfirmationEndpoint : Endpoint<ResendConfirmationRequest, AuthMessageResponse>
{
    private readonly IIdentityService _identityService;

    public ResendConfirmationEndpoint(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public override void Configure()
    {
        Post("/api/auth/resend-confirmation");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Resend Confirmation Code";
            s.Description = "Resends a new 6-digit confirmation code to user email.";
        });
    }

    public override async Task HandleAsync(ResendConfirmationRequest req, CancellationToken ct)
    {
        var result = await _identityService.ResendConfirmationCodeAsync(req.Email);

        if (result.IsFailure)
        {
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        Response = new AuthMessageResponse("If the email is registered, a new confirmation code has been sent.");
    }
}
