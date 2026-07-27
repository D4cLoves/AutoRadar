using AutoRadar.Application.Common.Interfaces;
using FastEndpoints;

namespace AutoRadar.Api.Features.Auth.Endpoints;

public record RegisterRequest(string Email, string Password);
public record AuthMessageResponse(string Message);

public class RegisterEndpoint : Endpoint<RegisterRequest, AuthMessageResponse>
{
    private readonly IIdentityService _identityService;

    public RegisterEndpoint(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public override void Configure()
    {
        Post("/api/auth/register");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "User Registration";
            s.Description = "Registers a new user and sends an email confirmation code.";
        });
    }

    public override async Task HandleAsync(RegisterRequest req, CancellationToken ct)
    {
        var result = await _identityService.RegisterAsync(req.Email, req.Password);

        if (result.IsFailure)
        {
            AddError(result.Error.Description);
            ThrowIfAnyErrors();
            return;
        }

        Response = new AuthMessageResponse("User registered successfully. Confirmation code sent to email.");
    }
}
