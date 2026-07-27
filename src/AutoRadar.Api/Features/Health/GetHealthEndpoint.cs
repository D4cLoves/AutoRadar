using FastEndpoints;

namespace AutoRadar.Api.Features.Health;

public class GetHealthEndpoint : EndpointWithoutRequest<GetHealthResponse>
{
    public override void Configure()
    {
        Get("/api/health");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "System Health Check";
            s.Description = "Returns the status of the AutoRadar Core API service";
        });
    }

    public override Task HandleAsync(CancellationToken ct)
    {
        Response = new GetHealthResponse
        {
            Status = "Healthy",
            Service = "AutoRadar.Api",
            Timestamp = DateTime.UtcNow
        };

        return Task.CompletedTask;
    }
}

public class GetHealthResponse
{
    public string Status { get; set; } = string.Empty;
    public string Service { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
