using AutoRadar.Application.Common.Interfaces;
using FastEndpoints;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public record ConfirmEmailRequest(string Email, string Code);

public class ConfirmEmailEndpoint : Endpoint<ConfirmEmailRequest, AuthMessageResponse>
{
    private readonly IIdentityService _identityService;

    public ConfirmEmailEndpoint(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public override void Configure()
    {
        Post("/api/auth/confirm-email");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Confirm Email";
            s.Description = "Confirms email using 6-digit verification code.";
        });
    }

    public override async Task HandleAsync(ConfirmEmailRequest req, CancellationToken ct)
    {
        var result = await _identityService.ConfirmEmailAsync(req.Email, req.Code);

        if (result.IsFailure)
        {
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        Response = new AuthMessageResponse("Email confirmed successfully.");
    }
}
